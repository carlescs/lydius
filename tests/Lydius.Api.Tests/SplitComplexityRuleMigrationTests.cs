using Lydius.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Lydius.Api.Tests;

/// <summary>
/// Splitting <c>csharp/complexity</c> into the cyclomatic and cognitive rules keeps each project's calculation,
/// maximum and turned-off state, renames stored findings by calculation, and reverses on downgrade (ADR 0046).
/// </summary>
public sealed class SplitComplexityRuleMigrationTests : IAsyncLifetime
{
    private const string Before = "20261208203518_RenameCyclomaticComplexityRule";
    private const string After = "20261209053131_SplitComplexityRule";

    private static readonly Guid Defaults = Guid.Parse("00000000-0000-0000-0000-000000000101");
    private static readonly Guid Cognitive = Guid.Parse("00000000-0000-0000-0000-000000000102");
    private static readonly Guid Off = Guid.Parse("00000000-0000-0000-0000-000000000103");
    private static readonly Guid AnalysisId = Guid.Parse("00000000-0000-0000-0000-000000000201");

    private readonly PostgresDatabase database = new() { Migrate = false };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => database.InitializeAsync();

    public ValueTask DisposeAsync() => database.DisposeAsync();

    [Fact]
    public async Task Splits_the_rule_by_calculation_and_reverses_on_downgrade()
    {
        await using (var db = database.CreateDbContext())
        {
            await db.GetService<IMigrator>().MigrateAsync(Before, Ct);
            await db.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO projects ("Id", "Name", "CreatedAt", "MainBranch", "TokenHash", "DisabledRules", "RuleSettings") VALUES
                    ('00000000-0000-0000-0000-000000000101', 'defaults', now(), 'main', 'h1', ARRAY['secret/jwt'], '{{"csharp/complexity":{{"max":25}}}}'::jsonb),
                    ('00000000-0000-0000-0000-000000000102', 'cognitive', now(), 'main', 'h2', ARRAY[]::text[], '{{"csharp/complexity":{{"calculation":"Cognitive","max":20}}}}'::jsonb),
                    ('00000000-0000-0000-0000-000000000103', 'off', now(), 'main', 'h3', ARRAY['csharp/complexity'], '{{}}'::jsonb);
                INSERT INTO branches ("Id", "ProjectId", "Name", "IsMain", "CreatedAt") VALUES
                    ('00000000-0000-0000-0000-000000000111', '00000000-0000-0000-0000-000000000101', 'main', true, now());
                INSERT INTO analyses ("Id", "BranchId", "CommitSha", "CreatedAt", "GateStatus", "GateReason", "NewIssues", "ExistingIssues", "FixedIssues", "DismissedIssues") VALUES
                    ('00000000-0000-0000-0000-000000000201', '00000000-0000-0000-0000-000000000111', 'a1a1a1a', now(), 0, 'Passed', 0, 3, 0, 0);
                INSERT INTO findings ("AnalysisId", "Fingerprint", "RuleId", "Kind", "Severity", "FilePath", "Message", "IsNew") VALUES
                    ('00000000-0000-0000-0000-000000000201', 'fp1', 'csharp/complexity', 0, 1, 'Router.cs', '''Route'' has a cyclomatic complexity of 17, above the maximum of 15. Split it into smaller methods.', false),
                    ('00000000-0000-0000-0000-000000000201', 'fp2', 'csharp/complexity', 0, 1, 'Router.cs', '''Map'' has a cognitive complexity of 21, above the maximum of 15. Split it into smaller methods.', false),
                    ('00000000-0000-0000-0000-000000000201', 'fp3', 'csharp/weak-hash', 0, 2, 'Hash.cs', 'weak hash', false);
                """,
                Ct);
            await db.GetService<IMigrator>().MigrateAsync(After, Ct);
        }

        await using (var after = database.CreateDbContext())
        {
            var defaults = await after.Projects.Where(p => p.Id == Defaults).Select(p => new { p.DisabledRules, p.RuleSettings }).SingleAsync(Ct);
            var cognitive = await after.Projects.Where(p => p.Id == Cognitive).Select(p => new { p.DisabledRules, p.RuleSettings }).SingleAsync(Ct);
            var off = await after.Projects.Where(p => p.Id == Off).Select(p => new { p.DisabledRules, p.RuleSettings }).SingleAsync(Ct);
            var findings = await after.Findings.Where(f => f.AnalysisId == AnalysisId).OrderBy(f => f.Fingerprint).ToListAsync(Ct);

            Assert.Equal(["secret/jwt", "csharp/cognitive-complexity"], defaults.DisabledRules);
            Assert.Equal(["csharp/cyclomatic-complexity"], defaults.RuleSettings.Keys);
            Assert.Equal(25, defaults.RuleSettings["csharp/cyclomatic-complexity"]["max"].GetInt32());

            Assert.Equal(["csharp/cyclomatic-complexity"], cognitive.DisabledRules);
            Assert.Equal(["csharp/cognitive-complexity"], cognitive.RuleSettings.Keys);
            Assert.Equal(["max"], cognitive.RuleSettings["csharp/cognitive-complexity"].Keys);
            Assert.Equal(20, cognitive.RuleSettings["csharp/cognitive-complexity"]["max"].GetInt32());

            Assert.Equal(["csharp/cyclomatic-complexity", "csharp/cognitive-complexity"], off.DisabledRules);
            Assert.Empty(off.RuleSettings);

            Assert.Equal(["csharp/cyclomatic-complexity", "csharp/cognitive-complexity", "csharp/weak-hash"], findings.Select(f => f.RuleId));

            await after.GetService<IMigrator>().MigrateAsync(Before, Ct);
        }

        await using var reverted = database.CreateDbContext();
        var defaultsAfterDown = await reverted.Projects.Where(p => p.Id == Defaults).Select(p => new { p.DisabledRules, p.RuleSettings }).SingleAsync(Ct);
        var cognitiveAfterDown = await reverted.Projects.Where(p => p.Id == Cognitive).Select(p => new { p.DisabledRules, p.RuleSettings }).SingleAsync(Ct);
        var offAfterDown = await reverted.Projects.Where(p => p.Id == Off).Select(p => new { p.DisabledRules, p.RuleSettings }).SingleAsync(Ct);
        var findingsAfterDown = await reverted.Findings.Where(f => f.AnalysisId == AnalysisId).OrderBy(f => f.Fingerprint).ToListAsync(Ct);

        Assert.Equal(["secret/jwt"], defaultsAfterDown.DisabledRules);
        Assert.Equal(25, defaultsAfterDown.RuleSettings["csharp/complexity"]["max"].GetInt32());
        Assert.False(defaultsAfterDown.RuleSettings["csharp/complexity"].ContainsKey("calculation"));

        Assert.Empty(cognitiveAfterDown.DisabledRules);
        Assert.Equal("Cognitive", cognitiveAfterDown.RuleSettings["csharp/complexity"]["calculation"].GetString());
        Assert.Equal(20, cognitiveAfterDown.RuleSettings["csharp/complexity"]["max"].GetInt32());

        Assert.Equal(["csharp/complexity"], offAfterDown.DisabledRules);
        Assert.Empty(offAfterDown.RuleSettings);

        Assert.Equal(["csharp/complexity", "csharp/complexity", "csharp/weak-hash"], findingsAfterDown.Select(f => f.RuleId));
    }
}
