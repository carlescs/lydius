using Lydius.Core.Dependencies;
using Lydius.Core.Findings;
using Lydius.Testing;
using Lydius.Worker.Osv;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Lydius.Worker.Tests;

public sealed class AdvisorySyncServiceTests(PostgresDatabase database) : IClassFixture<PostgresDatabase>, IAsyncLifetime
{
    private static readonly DateTimeOffset Later = new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public async ValueTask InitializeAsync() => await database.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task First_sync_loads_the_full_archive_and_records_progress()
    {
        var osv = new FakeOsv().WithArchive(
            "NuGet",
            ("GHSA-5crp-9r3c-p9vr", FakeOsv.Fixture("GHSA-5crp-9r3c-p9vr")),
            ("GHSA-ghhp-997w-qr28", FakeOsv.Fixture("GHSA-ghhp-997w-qr28")),
            ("MAL-2026-20765", FakeOsv.Fixture("MAL-2026-20765")));

        var result = await CreateService(osv).SyncAsync(Ecosystem.NuGet, TestContext.Current.CancellationToken);

        Assert.Equal(new SyncResult(Ecosystem.NuGet, WasFullSync: true, 3), result);
        await using var db = database.CreateDbContext();
        var advisories = await db.Advisories.Include(a => a.Packages).OrderBy(a => a.Id).ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal(["GHSA-5crp-9r3c-p9vr", "GHSA-ghhp-997w-qr28", "MAL-2026-20765"], advisories.Select(a => a.Id));
        Assert.Equal([Severity.High, Severity.Critical, Severity.Critical], advisories.Select(a => a.Severity));
        Assert.Equal(3, advisories[1].Packages.Count); // three affected ranges for System.Text.Encodings.Web
        Assert.All(advisories[1].Packages, p => Assert.Equal("system.text.encodings.web", p.Name));
        Assert.Contains("CVE-2021-26701", advisories[1].Aliases);

        var state = await db.AdvisorySyncStates.SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal(advisories.Max(a => a.Modified), state.LastModified);
    }

    [Fact]
    public async Task Later_syncs_fetch_only_changed_advisories_and_apply_withdrawals()
    {
        var osv = new FakeOsv().WithArchive(
            "npm",
            ("GHSA-35jh-r3h4-6jhm", FakeOsv.Fixture("GHSA-35jh-r3h4-6jhm")),
            ("GHSA-xvch-5gv4-984h", FakeOsv.Fixture("GHSA-xvch-5gv4-984h")));
        var service = CreateService(osv);
        await service.SyncAsync(Ecosystem.Npm, TestContext.Current.CancellationToken);

        osv.WithModifiedIndex("npm", (Later, "GHSA-xvch-5gv4-984h"), (new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero), "GHSA-35jh-r3h4-6jhm"))
            .WithAdvisory("npm", "GHSA-xvch-5gv4-984h", FakeOsv.Modified("GHSA-xvch-5gv4-984h", Later, withdrawn: Later));
        osv.Handler.Requests.Clear();

        var result = await service.SyncAsync(Ecosystem.Npm, TestContext.Current.CancellationToken);

        Assert.Equal(new SyncResult(Ecosystem.Npm, WasFullSync: false, 1), result);
        Assert.Equal(["/npm/modified_id.csv", "/npm/GHSA-xvch-5gv4-984h.json"], osv.Handler.Requests);
        await using var db = database.CreateDbContext();
        var minimist = await db.Advisories.SingleAsync(a => a.Id == "GHSA-xvch-5gv4-984h", TestContext.Current.CancellationToken);
        Assert.Equal(Later, minimist.Withdrawn);
        Assert.Equal(Later, (await db.AdvisorySyncStates.SingleAsync(TestContext.Current.CancellationToken)).LastModified);
        Assert.Equal(0, await db.AdvisoryPackages.CountAsync(p => p.AdvisoryId == "GHSA-xvch-5gv4-984h", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Falls_back_to_full_sync_when_too_much_changed_and_skips_unchanged_advisories()
    {
        var osv = new FakeOsv().WithArchive(
            "npm",
            ("GHSA-35jh-r3h4-6jhm", FakeOsv.Fixture("GHSA-35jh-r3h4-6jhm")),
            ("GHSA-xvch-5gv4-984h", FakeOsv.Fixture("GHSA-xvch-5gv4-984h")));
        var service = CreateService(osv, fullSyncThreshold: 1);
        await service.SyncAsync(Ecosystem.Npm, TestContext.Current.CancellationToken);

        await using var beforeDb = database.CreateDbContext();
        var unchangedBefore = await beforeDb.AdvisoryPackages
            .Where(p => p.AdvisoryId == "GHSA-35jh-r3h4-6jhm")
            .OrderBy(p => p.Id)
            .Select(p => p.Id)
            .ToListAsync(TestContext.Current.CancellationToken);
        var changedBefore = await beforeDb.AdvisoryPackages
            .Where(p => p.AdvisoryId == "GHSA-xvch-5gv4-984h")
            .OrderBy(p => p.Id)
            .Select(p => p.Id)
            .ToListAsync(TestContext.Current.CancellationToken);
        Assert.All(
            await beforeDb.AdvisoryPackages.Select(p => p.AffectedJson).ToListAsync(TestContext.Current.CancellationToken),
            json =>
            {
                Assert.DoesNotContain("\"package\"", json, StringComparison.Ordinal);
                Assert.DoesNotContain("\"GIT\"", json, StringComparison.Ordinal);
            });

        osv.WithModifiedIndex("npm", (Later, "GHSA-xvch-5gv4-984h"), (Later.AddSeconds(-1), "OTHER-1"))
            .WithArchive(
                "npm",
                ("GHSA-35jh-r3h4-6jhm", FakeOsv.Fixture("GHSA-35jh-r3h4-6jhm")),
                ("GHSA-xvch-5gv4-984h", FakeOsv.Modified("GHSA-xvch-5gv4-984h", Later)));

        var result = await service.SyncAsync(Ecosystem.Npm, TestContext.Current.CancellationToken);

        Assert.True(result.WasFullSync);
        await using var afterDb = database.CreateDbContext();
        var unchangedAfter = await afterDb.AdvisoryPackages
            .Where(p => p.AdvisoryId == "GHSA-35jh-r3h4-6jhm")
            .OrderBy(p => p.Id)
            .Select(p => p.Id)
            .ToListAsync(TestContext.Current.CancellationToken);
        var changedAfter = await afterDb.AdvisoryPackages
            .Where(p => p.AdvisoryId == "GHSA-xvch-5gv4-984h")
            .OrderBy(p => p.Id)
            .Select(p => p.Id)
            .ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal(unchangedBefore, unchangedAfter);
        Assert.NotEqual(changedBefore, changedAfter);
    }

    [Fact]
    public async Task Only_supported_ecosystems_packages_are_stored()
    {
        // GHSA-35jh-r3h4-6jhm also lists a RubyGems package, which is not stored.
        var osv = new FakeOsv().WithArchive("npm", ("GHSA-35jh-r3h4-6jhm", FakeOsv.Fixture("GHSA-35jh-r3h4-6jhm")));

        await CreateService(osv).SyncAsync(Ecosystem.Npm, TestContext.Current.CancellationToken);

        await using var db = database.CreateDbContext();
        var names = await db.AdvisoryPackages.OrderBy(p => p.Name).Select(p => p.Name).ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal(["lodash", "lodash-es", "lodash-template", "lodash.template"], names);
    }

    [Fact]
    public async Task Affected_entries_without_a_package_are_skipped_not_the_whole_advisory()
    {
        var osv = new FakeOsv().WithArchive(
            "NuGet", ("GHSA-5crp-9r3c-p9vr", FakeOsv.WithPackagelessAffected("GHSA-5crp-9r3c-p9vr")));

        var result = await CreateService(osv).SyncAsync(Ecosystem.NuGet, TestContext.Current.CancellationToken);

        Assert.Equal(1, result.AdvisoriesWritten);
        await using var db = database.CreateDbContext();
        var package = await db.AdvisoryPackages.SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal(("GHSA-5crp-9r3c-p9vr", "newtonsoft.json"), (package.AdvisoryId, package.Name));
    }

    [Fact]
    public async Task Incremental_sync_stores_advisories_with_packageless_entries_and_records_progress()
    {
        var osv = new FakeOsv().WithArchive("NuGet", ("GHSA-ghhp-997w-qr28", FakeOsv.Fixture("GHSA-ghhp-997w-qr28")));
        var service = CreateService(osv);
        await service.SyncAsync(Ecosystem.NuGet, TestContext.Current.CancellationToken);
        osv.WithModifiedIndex("NuGet", (Later, "GHSA-5crp-9r3c-p9vr"))
            .WithAdvisory("NuGet", "GHSA-5crp-9r3c-p9vr", FakeOsv.WithPackagelessAffected("GHSA-5crp-9r3c-p9vr", Later));

        var result = await service.SyncAsync(Ecosystem.NuGet, TestContext.Current.CancellationToken);

        Assert.Equal(new SyncResult(Ecosystem.NuGet, WasFullSync: false, 1), result);
        await using var db = database.CreateDbContext();
        Assert.True(await db.Advisories.AnyAsync(a => a.Id == "GHSA-5crp-9r3c-p9vr", TestContext.Current.CancellationToken));
        Assert.Equal(Later, (await db.AdvisorySyncStates.SingleAsync(TestContext.Current.CancellationToken)).LastModified);
    }

    [Fact]
    public async Task Incremental_sync_skips_an_unreadable_advisory_instead_of_failing()
    {
        var osv = new FakeOsv().WithArchive("NuGet", ("GHSA-ghhp-997w-qr28", FakeOsv.Fixture("GHSA-ghhp-997w-qr28")));
        var service = CreateService(osv);
        await service.SyncAsync(Ecosystem.NuGet, TestContext.Current.CancellationToken);
        osv.WithModifiedIndex("NuGet", (Later, "BROKEN-1"), (Later.AddSeconds(-1), "GHSA-5crp-9r3c-p9vr"))
            .WithAdvisory("NuGet", "BROKEN-1", "{ nope")
            .WithAdvisory("NuGet", "GHSA-5crp-9r3c-p9vr", FakeOsv.Modified("GHSA-5crp-9r3c-p9vr", Later.AddSeconds(-1)));

        var result = await service.SyncAsync(Ecosystem.NuGet, TestContext.Current.CancellationToken);

        Assert.Equal(new SyncResult(Ecosystem.NuGet, WasFullSync: false, 1), result);
        await using var db = database.CreateDbContext();
        Assert.Equal(Later, (await db.AdvisorySyncStates.SingleAsync(TestContext.Current.CancellationToken)).LastModified);
    }

    private AdvisorySyncService CreateService(FakeOsv osv, int fullSyncThreshold = 2000)
    {
        var options = Options.Create(new AdvisorySyncOptions { BatchSize = 2, FullSyncThreshold = fullSyncThreshold });
        var time = new FakeTimeProvider(Later);
        var store = new AdvisoryStore(database.CreateDbContext(), time);
        var checker = new ProjectAdvisoryChecker(database.CreateDbContext(), time, NullLogger<ProjectAdvisoryChecker>.Instance);
        return new AdvisorySyncService(osv.CreateClient(), store, checker, options, NullLogger<AdvisorySyncService>.Instance);
    }
}
