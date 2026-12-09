using System.Text.Json;
using Lydius.Core.Rules;
using Lydius.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Lydius.Api.Tests;

/// <summary>
/// Renaming <c>csharp/cyclomatic-complexity</c> to <c>csharp/complexity</c> preserves project disabled rules,
/// rule settings, and finding history, and reverses cleanly on downgrade.
/// </summary>
public sealed class ComplexityRuleMigrationTests : IAsyncLifetime
{
    private const string Before = "20261208184012_AddIssueDismissedInAnalysis";
    private const string After = "20261208203518_RenameCyclomaticComplexityRule";

    private static readonly Guid ProjectWithLegacySettings = Guid.Parse("00000000-0000-0000-0000-000000000101");
    private static readonly Guid ProjectWithBothIds = Guid.Parse("00000000-0000-0000-0000-000000000102");
    private static readonly Guid AnalysisId = Guid.Parse("00000000-0000-0000-0000-000000000201");

    private readonly PostgresDatabase database = new() { Migrate = false };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => database.InitializeAsync();

    public ValueTask DisposeAsync() => database.DisposeAsync();

    [Fact]
    public async Task Renames_rule_id_in_projects_and_findings_and_reverses_on_downgrade()
    {
        await using (var db = database.CreateDbContext())
        {
            await db.GetService<IMigrator>().MigrateAsync(Before, Ct);
            await db.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO projects ("Id", "Name", "CreatedAt", "MainBranch", "TokenHash", "DisabledRules", "RuleSettings") VALUES
                    ('00000000-0000-0000-0000-000000000101', 'legacy', now(), 'main', 'h1', ARRAY['csharp/cyclomatic-complexity', 'secret/jwt'], '{{"csharp/cyclomatic-complexity":{{"max":25}}}}'::jsonb),
                    ('00000000-0000-0000-0000-000000000102', 'both', now(), 'main', 'h2', ARRAY['csharp/cyclomatic-complexity', 'csharp/complexity'], '{{"csharp/cyclomatic-complexity":{{"max":10}},"csharp/complexity":{{"max":20}}}}'::jsonb);
                INSERT INTO branches ("Id", "ProjectId", "Name", "IsMain", "CreatedAt") VALUES
                    ('00000000-0000-0000-0000-000000000111', '00000000-0000-0000-0000-000000000101', 'main', true, now());
                INSERT INTO analyses ("Id", "BranchId", "CommitSha", "CreatedAt", "GateStatus", "GateReason", "NewIssues", "ExistingIssues", "FixedIssues", "DismissedIssues") VALUES
                    ('00000000-0000-0000-0000-000000000201', '00000000-0000-0000-0000-000000000111', 'a1a1a1a', now(), 0, 'Passed', 0, 2, 0, 0);
                INSERT INTO findings ("AnalysisId", "Fingerprint", "RuleId", "Kind", "Severity", "FilePath", "Message", "IsNew") VALUES
                    ('00000000-0000-0000-0000-000000000201', 'fp1', 'csharp/cyclomatic-complexity', 0, 1, 'Router.cs', 'too complex', false),
                    ('00000000-0000-0000-0000-000000000201', 'fp2', 'csharp/weak-hash', 0, 2, 'Hash.cs', 'weak hash', false);
                """,
                Ct);
            await db.GetService<IMigrator>().MigrateAsync(After, Ct);
        }

        await using (var after = database.CreateDbContext())
        {
            var legacy = await after.Projects.Where(p => p.Id == ProjectWithLegacySettings).Select(p => new { p.DisabledRules, p.RuleSettings }).SingleAsync(Ct);
            var both = await after.Projects.Where(p => p.Id == ProjectWithBothIds).Select(p => new { p.DisabledRules, p.RuleSettings }).SingleAsync(Ct);
            var findings = await after.Findings.Where(f => f.AnalysisId == AnalysisId).OrderBy(f => f.Fingerprint).ToListAsync(Ct);

            Assert.Equal(["csharp/complexity", "secret/jwt"], legacy.DisabledRules);
            Assert.False(legacy.RuleSettings.ContainsKey("csharp/cyclomatic-complexity"));
            Assert.Equal(25, legacy.RuleSettings["csharp/complexity"]["max"].GetInt32());

            Assert.Equal(["csharp/complexity"], both.DisabledRules);
            Assert.False(both.RuleSettings.ContainsKey("csharp/cyclomatic-complexity"));
            Assert.Equal(20, both.RuleSettings["csharp/complexity"]["max"].GetInt32());

            Assert.Equal(["csharp/complexity", "csharp/weak-hash"], findings.Select(f => f.RuleId));

            await after.GetService<IMigrator>().MigrateAsync(Before, Ct);
        }

        await using var reverted = database.CreateDbContext();
        var legacyAfterDown = await reverted.Projects.Where(p => p.Id == ProjectWithLegacySettings).Select(p => new { p.DisabledRules, p.RuleSettings }).SingleAsync(Ct);
        var findingsAfterDown = await reverted.Findings.Where(f => f.AnalysisId == AnalysisId).OrderBy(f => f.Fingerprint).ToListAsync(Ct);
        Assert.Equal(["csharp/cyclomatic-complexity", "secret/jwt"], legacyAfterDown.DisabledRules);
        Assert.Equal(25, legacyAfterDown.RuleSettings["csharp/cyclomatic-complexity"]["max"].GetInt32());
        Assert.Equal(["csharp/cyclomatic-complexity", "csharp/weak-hash"], findingsAfterDown.Select(f => f.RuleId));
    }
}
