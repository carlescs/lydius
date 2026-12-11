using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Data;
using Lydius.Data.Entities;
using Lydius.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace Lydius.Worker.Tests;

public sealed class RetentionCleanupTests(PostgresDatabase database) : IClassFixture<PostgresDatabase>, IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2030, 6, 1, 12, 0, 0, TimeSpan.Zero);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await database.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Prunes_expired_analyses_while_keeping_branch_latest_baselines_and_open_issues()
    {
        var projectId = Guid.NewGuid();
        var mainBranchId = Guid.NewGuid();
        var staleBranchId = Guid.NewGuid();

        var oldExpiredAnalysisId = Guid.NewGuid();
        var activeBaselineId = Guid.NewGuid();
        var openIssueLastSeenId = Guid.NewGuid();
        var mainLatestId = Guid.NewGuid();
        var staleBranchLatestId = Guid.NewGuid();

        await using (var db = database.CreateDbContext())
        {
            db.ServerSettings.Add(new ServerSettings { AnalysisRetentionDays = 30 });

            var sharedBlob = new ContentBlob { Hash = new string('a', 64), Content = "shared snippet" };
            var expiredOnlyBlob = new ContentBlob { Hash = new string('b', 64), Content = "expired snippet" };
            db.ContentBlobs.AddRange(sharedBlob, expiredOnlyBlob);

            var keptSnapshot = new DependencySnapshot { Hash = new string('1', 64), DependenciesJson = "[{\"name\":\"kept\"}]" };
            var expiredOnlySnapshot = new DependencySnapshot { Hash = new string('2', 64), DependenciesJson = "[{\"name\":\"old\"}]" };
            db.DependencySnapshots.AddRange(keptSnapshot, expiredOnlySnapshot);
            await db.SaveChangesAsync(Ct);

            db.Projects.Add(new Project
            {
                Id = projectId,
                Name = "retention-test",
                MainBranch = "main",
                TokenHash = "hash",
                CreatedAt = Now.AddDays(-200),
            });
            db.Branches.AddRange(
                new Branch { Id = mainBranchId, ProjectId = projectId, Name = "main", IsMain = true, CreatedAt = Now.AddDays(-200) },
                new Branch { Id = staleBranchId, ProjectId = projectId, Name = "feature/old", IsMain = false, CreatedAt = Now.AddDays(-100) });

            db.Analyses.AddRange(
                new Analysis
                {
                    Id = oldExpiredAnalysisId,
                    BranchId = mainBranchId,
                    CommitSha = "1111111",
                    CreatedAt = Now.AddDays(-60),
                    GateStatus = GateStatus.Passed,
                    GateReason = "old",
                    DependencySnapshotId = expiredOnlySnapshot.Id,
                    Findings =
                    [
                        Finding(oldExpiredAnalysisId, "fp-expired", expiredOnlyBlob.Hash),
                        Finding(oldExpiredAnalysisId, "fp-shared", sharedBlob.Hash),
                    ],
                },
                new Analysis
                {
                    Id = activeBaselineId,
                    BranchId = mainBranchId,
                    CommitSha = "2222222",
                    CreatedAt = Now.AddDays(-45),
                    GateStatus = GateStatus.Passed,
                    GateReason = "baseline of recent",
                    DependencySnapshotId = keptSnapshot.Id,
                },
                new Analysis
                {
                    Id = openIssueLastSeenId,
                    BranchId = mainBranchId,
                    CommitSha = "3333333",
                    CreatedAt = Now.AddDays(-40),
                    GateStatus = GateStatus.Passed,
                    GateReason = "open issue last seen",
                },
                new Analysis
                {
                    Id = mainLatestId,
                    BranchId = mainBranchId,
                    CommitSha = "4444444",
                    CreatedAt = Now.AddDays(-5),
                    BaselineAnalysisId = activeBaselineId,
                    GateStatus = GateStatus.Passed,
                    GateReason = "latest",
                    DependencySnapshotId = keptSnapshot.Id,
                    Findings = [Finding(mainLatestId, "fp-shared", sharedBlob.Hash)],
                },
                new Analysis
                {
                    Id = staleBranchLatestId,
                    BranchId = staleBranchId,
                    CommitSha = "5555555",
                    CreatedAt = Now.AddDays(-90),
                    GateStatus = GateStatus.Passed,
                    GateReason = "stale branch latest",
                });

            db.Issues.Add(new Issue
            {
                Id = Guid.NewGuid(),
                ProjectId = projectId,
                BranchId = mainBranchId,
                Fingerprint = "fp-suspended",
                Status = IssueStatus.Open,
                FirstSeenAnalysisId = openIssueLastSeenId,
                LastSeenAnalysisId = openIssueLastSeenId,
            });

            await db.SaveChangesAsync(Ct);
        }

        await using var cleanupDb = database.CreateDbContext();
        var result = await new RetentionCleanupService(cleanupDb, new FakeTimeProvider(Now)).CleanAsync(Ct);

        Assert.Equal(new RetentionCleanupResult(DeletedAnalyses: 1, DeletedDependencySnapshots: 1, DeletedContentBlobs: 1), result);

        var remainingAnalysisIds = await cleanupDb.Analyses.Select(a => a.Id).ToListAsync(Ct);
        Assert.DoesNotContain(oldExpiredAnalysisId, remainingAnalysisIds);
        Assert.Contains(activeBaselineId, remainingAnalysisIds);
        Assert.Contains(openIssueLastSeenId, remainingAnalysisIds);
        Assert.Contains(mainLatestId, remainingAnalysisIds);
        Assert.Contains(staleBranchLatestId, remainingAnalysisIds);

        Assert.Equal([new string('a', 64)], await cleanupDb.ContentBlobs.Select(b => b.Hash).ToListAsync(Ct));
        Assert.Equal([new string('1', 64)], await cleanupDb.DependencySnapshots.Select(s => s.Hash).ToListAsync(Ct));
    }

    [Fact]
    public async Task Zero_retention_keeps_all_analyses_while_reclaiming_orphaned_snapshots_and_blobs()
    {
        var projectId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var oldAnalysisId = Guid.NewGuid();
        var latestAnalysisId = Guid.NewGuid();

        await using (var db = database.CreateDbContext())
        {
            db.ServerSettings.Add(new ServerSettings { AnalysisRetentionDays = 0 });
            db.ContentBlobs.Add(new ContentBlob { Hash = new string('c', 64), Content = "orphan" });
            db.DependencySnapshots.Add(new DependencySnapshot { Hash = new string('3', 64), DependenciesJson = "[]" });

            db.Projects.Add(new Project { Id = projectId, Name = "keep-all", MainBranch = "main", TokenHash = "h2", CreatedAt = Now.AddDays(-400) });
            db.Branches.Add(new Branch { Id = branchId, ProjectId = projectId, Name = "main", IsMain = true, CreatedAt = Now.AddDays(-400) });
            db.Analyses.AddRange(
                new Analysis { Id = oldAnalysisId, BranchId = branchId, CommitSha = "aaaaaaa", CreatedAt = Now.AddDays(-365), GateStatus = GateStatus.Passed, GateReason = "old" },
                new Analysis { Id = latestAnalysisId, BranchId = branchId, CommitSha = "bbbbbbb", CreatedAt = Now.AddDays(-1), GateStatus = GateStatus.Passed, GateReason = "new" });
            await db.SaveChangesAsync(Ct);
        }

        await using var cleanupDb = database.CreateDbContext();
        var result = await new RetentionCleanupService(cleanupDb, new FakeTimeProvider(Now)).CleanAsync(Ct);

        Assert.Equal(new RetentionCleanupResult(DeletedAnalyses: 0, DeletedDependencySnapshots: 1, DeletedContentBlobs: 1), result);
        Assert.Equal(2, await cleanupDb.Analyses.CountAsync(Ct));
    }

    [Fact]
    public async Task Removes_branches_that_their_first_matching_rule_expires()
    {
        var mainProjectId = Guid.NewGuid();
        var overrideProjectId = Guid.NewGuid();
        var branchIds = new Dictionary<string, Guid>();

        await using (var db = database.CreateDbContext())
        {
            db.ServerSettings.Add(new ServerSettings
            {
                AnalysisRetentionDays = 0,
                BranchRetentionRules =
                [
                    new("claude/*", 7),
                    new("feature/keep-*", 0),
                    new("feature/*", 14),
                    new("qa", 90),
                    new("master", 90),
                ],
            });
            db.Projects.AddRange(
                new Project { Id = mainProjectId, Name = "inherits", MainBranch = "master", TokenHash = "b1", CreatedAt = Now.AddDays(-400) },
                // An empty override removes nothing in this project.
                new Project { Id = overrideProjectId, Name = "overrides", MainBranch = "main", TokenHash = "b2", CreatedAt = Now.AddDays(-400), BranchRetentionRules = [] });

            void AddBranch(Guid projectId, string name, int? daysSinceAnalysis, bool isMain = false, int createdDaysAgo = 300)
            {
                var id = Guid.NewGuid();
                branchIds[$"{projectId}:{name}"] = id;
                db.Branches.Add(new Branch { Id = id, ProjectId = projectId, Name = name, IsMain = isMain, CreatedAt = Now.AddDays(-createdDaysAgo) });
                if (daysSinceAnalysis is { } days)
                {
                    db.Analyses.Add(new Analysis { Id = Guid.NewGuid(), BranchId = id, CommitSha = "abcdef0", CreatedAt = Now.AddDays(-days), GateStatus = GateStatus.Passed, GateReason = name });
                }
            }

            AddBranch(mainProjectId, "master", 200, isMain: true); // the main branch: never removed
            AddBranch(mainProjectId, "claude/old", 8);
            AddBranch(mainProjectId, "claude/fresh", 6);
            AddBranch(mainProjectId, "feature/old", 15);
            AddBranch(mainProjectId, "feature/fresh", 13);
            AddBranch(mainProjectId, "feature/keep-forever", 300); // 0 days: kept, though feature/* would expire it
            AddBranch(mainProjectId, "qa", 91);
            AddBranch(mainProjectId, "develop", 300); // no rule matches
            AddBranch(mainProjectId, "claude/never-analyzed", null, createdDaysAgo: 10);
            AddBranch(overrideProjectId, "claude/old", 30);
            await db.SaveChangesAsync(Ct);

            var oldClaude = branchIds[$"{mainProjectId}:claude/old"];
            db.Issues.Add(new Issue { Id = Guid.NewGuid(), ProjectId = mainProjectId, BranchId = oldClaude, Fingerprint = "fp", Status = IssueStatus.Open });
            await db.SaveChangesAsync(Ct);
        }

        await using var cleanupDb = database.CreateDbContext();
        var result = await new RetentionCleanupService(cleanupDb, new FakeTimeProvider(Now)).CleanAsync(Ct);

        Assert.Equal(4, result.DeletedBranches);
        var remaining = await cleanupDb.Branches.Select(b => b.ProjectId + ":" + b.Name).ToListAsync(Ct);
        string[] expected =
        [
            $"{mainProjectId}:claude/fresh",
            $"{mainProjectId}:develop",
            $"{mainProjectId}:feature/fresh",
            $"{mainProjectId}:feature/keep-forever",
            $"{mainProjectId}:master",
            $"{overrideProjectId}:claude/old",
        ];
        Assert.Equal(expected.Order(StringComparer.Ordinal), remaining.Order(StringComparer.Ordinal));

        // Their analyses and issues went with them.
        Assert.Equal(6, await cleanupDb.Analyses.CountAsync(Ct));
        Assert.Equal(0, await cleanupDb.Issues.CountAsync(Ct));
    }

    [Fact]
    public async Task Keeps_blobs_that_fix_snippets_use()
    {
        var projectId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var baselineId = Guid.NewGuid();
        var fixingId = Guid.NewGuid();

        await using (var db = database.CreateDbContext())
        {
            db.ServerSettings.Add(new ServerSettings { AnalysisRetentionDays = 0 });
            db.ContentBlobs.AddRange(
                new ContentBlob { Hash = new string('d', 64), Content = "before" },
                new ContentBlob { Hash = new string('e', 64), Content = "after" });
            db.Projects.Add(new Project { Id = projectId, Name = "fixes", MainBranch = "main", TokenHash = "h3", CreatedAt = Now.AddDays(-10) });
            db.Branches.Add(new Branch { Id = branchId, ProjectId = projectId, Name = "main", IsMain = true, CreatedAt = Now.AddDays(-10) });
            var finding = Finding(baselineId, "fp-fixed", new string('d', 64));
            db.Analyses.AddRange(
                new Analysis { Id = baselineId, BranchId = branchId, CommitSha = "aaaaaaa", CreatedAt = Now.AddDays(-2), GateStatus = GateStatus.Passed, GateReason = "old", Findings = [finding] },
                new Analysis { Id = fixingId, BranchId = branchId, CommitSha = "bbbbbbb", CreatedAt = Now.AddDays(-1), GateStatus = GateStatus.Passed, GateReason = "new", BaselineAnalysisId = baselineId });
            await db.SaveChangesAsync(Ct);
            db.FixSnippets.Add(new FixSnippet { AnalysisId = fixingId, FindingId = finding.Id, SnippetStartLine = 1, SnippetHash = new string('e', 64) });
            await db.SaveChangesAsync(Ct);
        }

        await using var cleanupDb = database.CreateDbContext();
        var result = await new RetentionCleanupService(cleanupDb, new FakeTimeProvider(Now)).CleanAsync(Ct);

        Assert.Equal(0, result.DeletedContentBlobs);
        Assert.Equal(2, await cleanupDb.ContentBlobs.CountAsync(Ct));

        // Deleting the fixing analysis deletes its fixes; then the blob only they used goes.
        await cleanupDb.Analyses.Where(a => a.Id == fixingId).ExecuteDeleteAsync(Ct);
        result = await new RetentionCleanupService(cleanupDb, new FakeTimeProvider(Now)).CleanAsync(Ct);

        Assert.Equal(1, result.DeletedContentBlobs);
        Assert.Empty(await cleanupDb.FixSnippets.ToListAsync(Ct));
    }

    [Fact]
    public async Task Keeps_coverage_blobs_while_their_analysis_exists()
    {
        var projectId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var analysisId = Guid.NewGuid();

        await using (var db = database.CreateDbContext())
        {
            db.ServerSettings.Add(new ServerSettings { AnalysisRetentionDays = 0 });
            db.ContentBlobs.Add(new ContentBlob { Hash = new string('f', 64), Content = "[]" });
            db.Projects.Add(new Project { Id = projectId, Name = "coverage", MainBranch = "main", TokenHash = "h4", CreatedAt = Now.AddDays(-10) });
            db.Branches.Add(new Branch { Id = branchId, ProjectId = projectId, Name = "main", IsMain = true, CreatedAt = Now.AddDays(-10) });
            db.Analyses.Add(new Analysis
            {
                Id = analysisId, BranchId = branchId, CommitSha = "ccccccc", CreatedAt = Now.AddDays(-1), GateStatus = GateStatus.Passed,
                GateReason = "ok", CoverableLines = 1, CoveredLines = 1, CoverageHash = new string('f', 64),
            });
            await db.SaveChangesAsync(Ct);
        }

        await using var cleanupDb = database.CreateDbContext();
        var result = await new RetentionCleanupService(cleanupDb, new FakeTimeProvider(Now)).CleanAsync(Ct);
        Assert.Equal(0, result.DeletedContentBlobs);

        await cleanupDb.Analyses.Where(a => a.Id == analysisId).ExecuteDeleteAsync(Ct);
        result = await new RetentionCleanupService(cleanupDb, new FakeTimeProvider(Now)).CleanAsync(Ct);
        Assert.Equal(1, result.DeletedContentBlobs);
    }

    [Fact]
    public async Task Keeps_the_last_analysis_of_a_dismissed_issue()
    {
        var projectId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var expiredId = Guid.NewGuid();
        var dismissedLastSeenId = Guid.NewGuid();
        var latestId = Guid.NewGuid();

        await using (var db = database.CreateDbContext())
        {
            db.ServerSettings.Add(new ServerSettings { AnalysisRetentionDays = 30 });
            db.Projects.Add(new Project { Id = projectId, Name = "dismissed-retention", MainBranch = "main", TokenHash = "hash", CreatedAt = Now.AddDays(-200) });
            db.Branches.Add(new Branch { Id = branchId, ProjectId = projectId, Name = "main", IsMain = true, CreatedAt = Now.AddDays(-200) });
            db.Analyses.AddRange(
                new Analysis { Id = expiredId, BranchId = branchId, CommitSha = "1111111", CreatedAt = Now.AddDays(-90), GateReason = "old" },
                new Analysis { Id = dismissedLastSeenId, BranchId = branchId, CommitSha = "2222222", CreatedAt = Now.AddDays(-60), GateReason = "dismissed" },
                new Analysis { Id = latestId, BranchId = branchId, CommitSha = "3333333", CreatedAt = Now.AddDays(-1), GateReason = "latest" });
            db.Issues.Add(new Issue
            {
                Id = Guid.NewGuid(),
                ProjectId = projectId,
                BranchId = branchId,
                Fingerprint = "fp-dismissed",
                Status = IssueStatus.WontFix,
                FirstSeenAnalysisId = dismissedLastSeenId,
                LastSeenAnalysisId = dismissedLastSeenId,
                DismissedAt = Now.AddDays(-50),
            });
            await db.SaveChangesAsync(Ct);
        }

        await using var cleanupDb = database.CreateDbContext();
        var result = await new RetentionCleanupService(cleanupDb, new FakeTimeProvider(Now)).CleanAsync(Ct);

        Assert.Equal(1, result.DeletedAnalyses);
        Assert.Equal(
            new[] { dismissedLastSeenId, latestId }.Order(),
            (await cleanupDb.Analyses.Select(a => a.Id).ToListAsync(Ct)).Order());
    }

    private static FindingRecord Finding(Guid analysisId, string fingerprint, string snippetHash) => new()
    {
        AnalysisId = analysisId,
        Fingerprint = fingerprint,
        RuleId = "csharp/sql-injection",
        Kind = FindingKind.Sast,
        Severity = Severity.High,
        FilePath = "src/Test.cs",
        Line = 10,
        Message = "test",
        SnippetStartLine = 8,
        SnippetHash = snippetHash,
    };
}
