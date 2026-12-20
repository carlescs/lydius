using Lydius.Core.Contracts;
using Lydius.Core.Dependencies;
using Lydius.Core.Findings;
using Lydius.Core.Rules;
using Lydius.Data;
using Lydius.Data.Entities;
using Lydius.Testing;
using Lydius.Worker.Osv;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Lydius.Worker.Tests;

public sealed class ProjectAdvisoryCheckerTests(PostgresDatabase database) : IClassFixture<PostgresDatabase>, IAsyncLifetime
{
    private static readonly DateTimeOffset InitialTime = new(2029, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset SyncTime = new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public async ValueTask InitializeAsync() => await database.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Incremental_sync_creates_new_main_analysis_when_new_advisory_affects_project()
    {
        var ct = TestContext.Current.CancellationToken;
        var osv = new FakeOsv().WithArchive("npm", ("GHSA-35jh-r3h4-6jhm", FakeOsv.Fixture("GHSA-35jh-r3h4-6jhm")));
        var service = CreateService(osv);
        await service.SyncAsync(Ecosystem.Npm, ct);

        // Project uses minimist 1.2.5 (not affected by lodash GHSA-35jh-r3h4-6jhm), plus a carried code finding.
        var (projectId, mainBranchId, initialMainAnalysisId, featureBranchId) = await SeedProjectAsync(
            "web-app",
            [
                new UploadedDependency(Ecosystem.Npm, "express", "4.18.2", IsDirect: true, "package-lock.json", [new PackageRef("minimist", "1.2.5")]),
                new UploadedDependency(Ecosystem.Npm, "minimist", "1.2.5", IsDirect: false, "package-lock.json"),
            ],
            ct);

        // New advisory GHSA-xvch-5gv4-984h affects minimist 1.2.5.
        osv.WithModifiedIndex("npm", (SyncTime, "GHSA-xvch-5gv4-984h"))
            .WithAdvisory("npm", "GHSA-xvch-5gv4-984h", FakeOsv.Fixture("GHSA-xvch-5gv4-984h"));

        var result = await service.SyncAsync(Ecosystem.Npm, ct);

        Assert.Equal(1, result.ProjectsUpdated);
        Assert.Equal(1, result.NewProjectAdvisories);
        Assert.Contains("1 project updated (1 new advisory)", AdvisorySyncWorker.Summarize([result]));

        await using var db = database.CreateDbContext();
        var mainAnalyses = await db.Analyses
            .Include(a => a.Findings)
            .Where(a => a.BranchId == mainBranchId)
            .OrderBy(a => a.CreatedAt)
            .ToListAsync(ct);
        Assert.Equal(2, mainAnalyses.Count);

        var latest = mainAnalyses[1];
        Assert.Equal(initialMainAnalysisId, latest.BaselineAnalysisId);
        Assert.Equal(1, latest.NewIssues);
        Assert.Equal(1, latest.ExistingIssues); // carried code finding
        Assert.Equal(1, latest.AdvisoryNewIssues);
        Assert.Equal(0, latest.AdvisoryExistingIssues);
        Assert.Equal(GateStatus.Failed, latest.GateStatus);
        Assert.Equal(2, latest.Findings.Count);

        var scaFinding = Assert.Single(latest.Findings, f => f.Kind == FindingKind.Sca);
        Assert.Equal("GHSA-xvch-5gv4-984h", scaFinding.RuleId);
        Assert.True(scaFinding.IsNew);
        Assert.NotNull(scaFinding.DependencyPathsHash);

        var codeFinding = Assert.Single(latest.Findings, f => f.Kind == FindingKind.Sast);
        Assert.False(codeFinding.IsNew);

        // Feature branch is untouched.
        Assert.Equal(1, await db.Analyses.CountAsync(a => a.BranchId == featureBranchId, ct));
        Assert.True(await db.Issues.AnyAsync(i => i.ProjectId == projectId && i.BranchId == mainBranchId && i.Fingerprint == scaFinding.Fingerprint && i.Status == IssueStatus.Open, ct));
    }

    [Fact]
    public async Task Withdrawing_advisory_creates_new_main_analysis_and_marks_issue_fixed()
    {
        var ct = TestContext.Current.CancellationToken;
        var osv = new FakeOsv().WithArchive("npm", ("GHSA-xvch-5gv4-984h", FakeOsv.Fixture("GHSA-xvch-5gv4-984h")));
        var service = CreateService(osv);

        var (_, mainBranchId, _, _) = await SeedProjectAsync(
            "web-app",
            [new UploadedDependency(Ecosystem.Npm, "minimist", "1.2.5", IsDirect: true, "package-lock.json")],
            ct);

        // Full sync discovers GHSA-xvch-5gv4-984h on the project.
        var first = await service.SyncAsync(Ecosystem.Npm, ct);
        Assert.Equal(1, first.ProjectsUpdated);
        Assert.Equal(1, first.NewProjectAdvisories);

        // Now withdraw GHSA-xvch-5gv4-984h.
        osv.WithModifiedIndex("npm", (SyncTime, "GHSA-xvch-5gv4-984h"))
            .WithAdvisory("npm", "GHSA-xvch-5gv4-984h", FakeOsv.Modified("GHSA-xvch-5gv4-984h", SyncTime, withdrawn: SyncTime));

        var second = await service.SyncAsync(Ecosystem.Npm, ct);

        Assert.Equal(1, second.ProjectsUpdated);
        Assert.Equal(0, second.NewProjectAdvisories);

        await using var db = database.CreateDbContext();
        var latest = await db.Analyses
            .Include(a => a.Findings)
            .Where(a => a.BranchId == mainBranchId)
            .OrderByDescending(a => a.CreatedAt)
            .FirstAsync(ct);
        Assert.Equal(0, latest.AdvisoryNewIssues);
        Assert.Equal(0, latest.AdvisoryExistingIssues);
        Assert.Equal(1, latest.FixedIssues);
        Assert.DoesNotContain(latest.Findings, f => f.Kind == FindingKind.Sca);
        Assert.True(await db.Issues.AnyAsync(i => i.BranchId == mainBranchId && i.Status == IssueStatus.Fixed && i.FixedInAnalysisId == latest.Id, ct));
    }

    [Fact]
    public async Task Unrelated_advisory_does_not_create_new_analysis()
    {
        var ct = TestContext.Current.CancellationToken;
        var osv = new FakeOsv().WithArchive("npm", ("GHSA-35jh-r3h4-6jhm", FakeOsv.Fixture("GHSA-35jh-r3h4-6jhm")));
        var service = CreateService(osv);
        await service.SyncAsync(Ecosystem.Npm, ct);

        var (_, mainBranchId, _, _) = await SeedProjectAsync(
            "web-app",
            [new UploadedDependency(Ecosystem.Npm, "express", "4.18.2", IsDirect: true, "package-lock.json")],
            ct);

        osv.WithModifiedIndex("npm", (SyncTime, "GHSA-xvch-5gv4-984h"))
            .WithAdvisory("npm", "GHSA-xvch-5gv4-984h", FakeOsv.Fixture("GHSA-xvch-5gv4-984h"));

        var result = await service.SyncAsync(Ecosystem.Npm, ct);

        Assert.Equal(0, result.ProjectsUpdated);
        Assert.Equal(0, result.NewProjectAdvisories);
        await using var db = database.CreateDbContext();
        Assert.Equal(1, await db.Analyses.CountAsync(a => a.BranchId == mainBranchId, ct));
    }

    [Fact]
    public async Task Skips_project_when_sca_is_disabled_or_manifest_is_excluded()
    {
        var ct = TestContext.Current.CancellationToken;
        var osv = new FakeOsv().WithArchive("npm", ("GHSA-35jh-r3h4-6jhm", FakeOsv.Fixture("GHSA-35jh-r3h4-6jhm")));
        var service = CreateService(osv);
        await service.SyncAsync(Ecosystem.Npm, ct);

        var (_, disabledBranchId, _, _) = await SeedProjectAsync(
            "sca-disabled",
            [new UploadedDependency(Ecosystem.Npm, "minimist", "1.2.5", IsDirect: true, "package-lock.json")],
            ct,
            ruleStates: new RuleStates { [RuleCatalog.VulnerableDependencyId] = RuleState.Disabled });

        var (_, excludedBranchId, _, _) = await SeedProjectAsync(
            "path-excluded",
            [new UploadedDependency(Ecosystem.Npm, "minimist", "1.2.5", IsDirect: true, "vendor/package-lock.json")],
            ct,
            analysisExclusions: ["vendor/**"]);

        osv.WithModifiedIndex("npm", (SyncTime, "GHSA-xvch-5gv4-984h"))
            .WithAdvisory("npm", "GHSA-xvch-5gv4-984h", FakeOsv.Fixture("GHSA-xvch-5gv4-984h"));

        var result = await service.SyncAsync(Ecosystem.Npm, ct);

        Assert.Equal(0, result.ProjectsUpdated);
        await using var db = database.CreateDbContext();
        Assert.Equal(1, await db.Analyses.CountAsync(a => a.BranchId == disabledBranchId, ct));
        Assert.Equal(1, await db.Analyses.CountAsync(a => a.BranchId == excludedBranchId, ct));
    }

    private async Task<(Guid ProjectId, Guid MainBranchId, Guid InitialMainAnalysisId, Guid FeatureBranchId)> SeedProjectAsync(
        string name,
        IReadOnlyList<UploadedDependency> dependencies,
        CancellationToken ct,
        RuleStates? ruleStates = null,
        List<string>? analysisExclusions = null)
    {
        await using var db = database.CreateDbContext();
        var (hash, json) = DependencySnapshotJson.SerializeCanonical(dependencies);
        var snapshot = await db.DependencySnapshots.SingleOrDefaultAsync(s => s.Hash == hash, ct);
        if (snapshot is null)
        {
            snapshot = new DependencySnapshot { Hash = hash, DependenciesJson = json };
            db.DependencySnapshots.Add(snapshot);
            await db.SaveChangesAsync(ct);
        }

        var projectId = Guid.CreateVersion7(InitialTime);
        var mainBranchId = Guid.CreateVersion7(InitialTime);
        var featureBranchId = Guid.CreateVersion7(InitialTime.AddSeconds(1));
        var mainAnalysisId = Guid.CreateVersion7(InitialTime);
        var featureAnalysisId = Guid.CreateVersion7(InitialTime.AddSeconds(1));
        var codeFingerprint = Fingerprint.Compute("csharp/sql-injection", "src/Db.cs", "Query", "sql").Value;

        db.Projects.Add(new Project
        {
            Id = projectId,
            Name = name,
            TokenHash = DependencySnapshotJson.Sha256Hex(name),
            CreatedAt = InitialTime,
            RuleStates = ruleStates ?? [],
            AnalysisExclusions = analysisExclusions ?? [],
        });
        db.Branches.AddRange(
            new Branch { Id = mainBranchId, ProjectId = projectId, Name = "main", IsMain = true, CreatedAt = InitialTime },
            new Branch { Id = featureBranchId, ProjectId = projectId, Name = "feature/x", IsMain = false, CreatedAt = InitialTime });
        db.Analyses.AddRange(
            new Analysis
            {
                Id = mainAnalysisId,
                BranchId = mainBranchId,
                CommitSha = "1111111",
                CreatedAt = InitialTime,
                GateStatus = GateStatus.Passed,
                GateReason = "Baseline",
                ExistingIssues = 1,
                DependencySnapshotId = snapshot.Id,
                Findings =
                [
                    new FindingRecord
                    {
                        Fingerprint = codeFingerprint,
                        RuleId = "csharp/sql-injection",
                        Kind = FindingKind.Sast,
                        Severity = Severity.Medium,
                        FilePath = "src/Db.cs",
                        Line = 10,
                        Message = "SQL injection",
                    },
                ],
            },
            new Analysis
            {
                Id = featureAnalysisId,
                BranchId = featureBranchId,
                CommitSha = "2222222",
                CreatedAt = InitialTime,
                GateStatus = GateStatus.Passed,
                GateReason = "Baseline",
                DependencySnapshotId = snapshot.Id,
            });
        db.Issues.Add(new Issue
        {
            Id = Guid.CreateVersion7(InitialTime),
            ProjectId = projectId,
            BranchId = mainBranchId,
            Fingerprint = codeFingerprint,
            Status = IssueStatus.Open,
            FirstSeenAnalysisId = mainAnalysisId,
            LastSeenAnalysisId = mainAnalysisId,
        });
        await db.SaveChangesAsync(ct);

        return (projectId, mainBranchId, mainAnalysisId, featureBranchId);
    }

    private AdvisorySyncService CreateService(FakeOsv osv)
    {
        var options = Options.Create(new AdvisorySyncOptions { BatchSize = 10, FullSyncThreshold = 2000 });
        var time = new FakeTimeProvider(SyncTime);
        var store = new AdvisoryStore(database.CreateDbContext(), time);
        var checker = new ProjectAdvisoryChecker(database.CreateDbContext(), time, NullLogger<ProjectAdvisoryChecker>.Instance);
        return new AdvisorySyncService(osv.CreateClient(), store, checker, options, NullLogger<AdvisorySyncService>.Instance);
    }
}
