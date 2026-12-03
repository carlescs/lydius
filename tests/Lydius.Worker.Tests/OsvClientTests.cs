using Lydius.Core.Dependencies;

namespace Lydius.Worker.Tests;

public sealed class OsvClientTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Reads_every_json_entry_of_the_archive_and_skips_broken_ones()
    {
        var osv = new FakeOsv().WithArchive(
            "npm",
            ("GHSA-35jh-r3h4-6jhm", FakeOsv.Fixture("GHSA-35jh-r3h4-6jhm")),
            ("GHSA-xvch-5gv4-984h", FakeOsv.Fixture("GHSA-xvch-5gv4-984h")),
            ("BROKEN-1", "{ nope"));

        var ids = new List<string>();
        await foreach (var advisory in osv.CreateClient().GetAllAsync(Ecosystem.Npm, TestContext.Current.CancellationToken))
        {
            ids.Add(advisory.Id);
        }

        Assert.Equal(["GHSA-35jh-r3h4-6jhm", "GHSA-xvch-5gv4-984h"], ids.Order());
    }

    [Fact]
    public async Task Lists_only_advisories_modified_after_the_given_time()
    {
        var osv = new FakeOsv().WithModifiedIndex(
            "NuGet", (T0.AddHours(3), "C"), (T0.AddHours(2), "B"), (T0.AddHours(1), "A"), (T0, "OLD"));

        var changed = new List<string>();
        await foreach (var (_, id) in osv.CreateClient().GetModifiedSinceAsync(Ecosystem.NuGet, T0.AddHours(1), TestContext.Current.CancellationToken))
        {
            changed.Add(id);
        }

        Assert.Equal(["C", "B"], changed);
    }

    [Fact]
    public async Task Timestamps_are_compared_at_database_precision()
    {
        // As stored in PostgreSQL (microseconds) after syncing an advisory OSV dated with nanoseconds.
        var stored = new DateTimeOffset(2026, 12, 2, 17, 30, 46, TimeSpan.Zero).AddTicks(1_307_310);
        var osv = new FakeOsv();
        osv.Handler.MapText("/npm/modified_id.csv", "2026-12-02T17:30:46.130731727Z,MAL-1\n2026-12-02T17:30:46.130731000Z,MAL-0");

        var changed = new List<string>();
        await foreach (var (_, id) in osv.CreateClient().GetModifiedSinceAsync(Ecosystem.Npm, stored, TestContext.Current.CancellationToken))
        {
            changed.Add(id);
        }

        Assert.Empty(changed);
    }

    [Fact]
    public async Task Reads_advisories_whose_affected_entries_have_no_package()
    {
        var osv = new FakeOsv().WithAdvisory("NuGet", "GHSA-5crp-9r3c-p9vr", FakeOsv.WithPackagelessAffected("GHSA-5crp-9r3c-p9vr"));

        var advisory = await osv.CreateClient().GetAsync(Ecosystem.NuGet, "GHSA-5crp-9r3c-p9vr", TestContext.Current.CancellationToken);

        Assert.NotNull(advisory);
        Assert.Equal(2, advisory.Affected.Count);
        Assert.Null(advisory.Affected[1].Package);
    }

    [Fact]
    public async Task Returns_null_for_an_unreadable_advisory()
    {
        var osv = new FakeOsv().WithAdvisory("npm", "BROKEN-1", "{ nope");

        Assert.Null(await osv.CreateClient().GetAsync(Ecosystem.Npm, "BROKEN-1", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Returns_null_for_missing_advisory()
    {
        var osv = new FakeOsv();

        Assert.Null(await osv.CreateClient().GetAsync(Ecosystem.Npm, "GHSA-none", TestContext.Current.CancellationToken));
        Assert.Equal(["/npm/GHSA-none.json"], osv.Handler.Requests);
    }
}
