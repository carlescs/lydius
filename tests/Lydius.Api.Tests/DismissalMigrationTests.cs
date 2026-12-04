using Lydius.Core.Contracts;
using Lydius.Data.Entities;
using Lydius.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Lydius.Api.Tests;

/// <summary>
/// The migration to project-wide dismissals (ADR 0033) spreads existing dismissals to every branch and counts old
/// analyses again.
/// </summary>
public sealed class DismissalMigrationTests : IAsyncLifetime
{
    private const string Before = "20261204181954_AddIssueDismissals";

    private static readonly Guid Project = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Main = Guid.Parse("00000000-0000-0000-0000-000000000011");
    private static readonly Guid Feature = Guid.Parse("00000000-0000-0000-0000-000000000012");
    private static readonly Guid First = Guid.Parse("00000000-0000-0000-0000-000000000021");
    private static readonly Guid Second = Guid.Parse("00000000-0000-0000-0000-000000000022");

    private readonly PostgresDatabase database = new() { Migrate = false };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => database.InitializeAsync();

    public ValueTask DisposeAsync() => database.DisposeAsync();

    [Fact]
    public async Task Dismissals_spread_to_every_branch_and_analyses_are_counted_again()
    {
        await using (var db = database.CreateDbContext())
        {
            await db.GetService<IMigrator>().MigrateAsync(Before, Ct);
            await db.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO projects ("Id", "Name", "CreatedAt", "MainBranch", "TokenHash") VALUES ('00000000-0000-0000-0000-000000000001', 'p', now(), 'main', 'h');
                INSERT INTO branches ("Id", "ProjectId", "Name", "IsMain", "CreatedAt") VALUES
                    ('00000000-0000-0000-0000-000000000011', '00000000-0000-0000-0000-000000000001', 'main', true, now()), ('00000000-0000-0000-0000-000000000012', '00000000-0000-0000-0000-000000000001', 'feature', false, now());
                INSERT INTO analyses ("Id", "BranchId", "CommitSha", "CreatedAt", "BaselineAnalysisId", "GateStatus", "GateReason", "NewIssues", "ExistingIssues", "FixedIssues") VALUES
                    ('00000000-0000-0000-0000-000000000021', '00000000-0000-0000-0000-000000000011', 'a1', now(), NULL, 'Passed', 'First analysis: baseline established, no issues are new.', 0, 2, 0),
                    ('00000000-0000-0000-0000-000000000022', '00000000-0000-0000-0000-000000000012', 'b2', now(), '00000000-0000-0000-0000-000000000021', 'Failed', '1 new critical or high issue(s).', 1, 1, 0);
                INSERT INTO findings ("AnalysisId", "Fingerprint", "RuleId", "Kind", "Severity", "FilePath", "Message", "IsNew") VALUES
                    ('00000000-0000-0000-0000-000000000021', 'x', 'r', 'Sast', 'High', 'x.cs', 'm', false),
                    ('00000000-0000-0000-0000-000000000021', 'y', 'r', 'Sast', 'Medium', 'y.cs', 'm', false),
                    ('00000000-0000-0000-0000-000000000022', 'x', 'r', 'Sast', 'High', 'x.cs', 'm', false),
                    ('00000000-0000-0000-0000-000000000022', 'z', 'r', 'Sast', 'High', 'z.cs', 'm', true);
                INSERT INTO issues ("Id", "ProjectId", "BranchId", "Fingerprint", "RuleId", "Severity", "FilePath", "Message", "Status", "FirstSeenAnalysisId", "LastSeenAnalysisId", "DismissedAt", "DismissedBy", "DismissalComment") VALUES
                    (gen_random_uuid(), '00000000-0000-0000-0000-000000000001', '00000000-0000-0000-0000-000000000011', 'x', 'r', 'High', 'x.cs', 'm', 'FalsePositive', '00000000-0000-0000-0000-000000000021', '00000000-0000-0000-0000-000000000021', now(), 'alice', 'constant'),
                    (gen_random_uuid(), '00000000-0000-0000-0000-000000000001', '00000000-0000-0000-0000-000000000011', 'y', 'r', 'Medium', 'y.cs', 'm', 'Open', '00000000-0000-0000-0000-000000000021', '00000000-0000-0000-0000-000000000021', NULL, NULL, NULL),
                    (gen_random_uuid(), '00000000-0000-0000-0000-000000000001', '00000000-0000-0000-0000-000000000012', 'x', 'r', 'High', 'x.cs', 'm', 'Open', '00000000-0000-0000-0000-000000000022', '00000000-0000-0000-0000-000000000022', NULL, NULL, NULL),
                    (gen_random_uuid(), '00000000-0000-0000-0000-000000000001', '00000000-0000-0000-0000-000000000012', 'z', 'r', 'High', 'z.cs', 'm', 'WontFix', '00000000-0000-0000-0000-000000000022', '00000000-0000-0000-0000-000000000022', now(), 'bob', NULL);
                """,
                Ct);
            await db.Database.MigrateAsync(Ct);
        }

        await using var after = database.CreateDbContext();
        var featureX = await after.Issues.SingleAsync(i => i.BranchId == Feature && i.Fingerprint == "x", Ct);
        var first = await after.Analyses.SingleAsync(a => a.Id == First, Ct);
        var second = await after.Analyses.SingleAsync(a => a.Id == Second, Ct);

        Assert.Equal((IssueStatus.FalsePositive, "alice", "constant"), (featureX.Status, featureX.DismissedBy, featureX.DismissalComment));
        Assert.Equal((0, 1, 1, GateStatus.Passed), (first.NewIssues, first.ExistingIssues, first.DismissedIssues, first.GateStatus));
        Assert.StartsWith("First analysis", first.GateReason, StringComparison.Ordinal);
        Assert.Equal((0, 0, 2, GateStatus.Passed), (second.NewIssues, second.ExistingIssues, second.DismissedIssues, second.GateStatus));
        Assert.Equal("No new critical or high issues.", second.GateReason);
    }
}
