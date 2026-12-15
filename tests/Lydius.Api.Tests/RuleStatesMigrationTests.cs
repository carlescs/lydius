using Lydius.Core.Rules;
using Lydius.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Lydius.Api.Tests;

/// <summary>Each rule a project turned off becomes a <c>Disabled</c> state, and back on downgrade (ADR 0069).</summary>
public sealed class RuleStatesMigrationTests : IAsyncLifetime
{
    private const string Before = "20261213191127_AddArchitectureMetrics";
    private const string After = "20261215065235_ReplaceDisabledRulesWithRuleStates";

    private static readonly Guid WithRules = Guid.Parse("00000000-0000-0000-0000-000000000301");
    private static readonly Guid WithoutRules = Guid.Parse("00000000-0000-0000-0000-000000000302");

    private readonly PostgresDatabase database = new() { Migrate = false };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => database.InitializeAsync();

    public ValueTask DisposeAsync() => database.DisposeAsync();

    [Fact]
    public async Task Turned_off_rules_become_disabled_states_and_come_back_on_downgrade()
    {
        await using (var db = database.CreateDbContext())
        {
            await db.GetService<IMigrator>().MigrateAsync(Before, Ct);
            await db.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO projects ("Id", "Name", "CreatedAt", "MainBranch", "TokenHash", "DisabledRules") VALUES
                    ('00000000-0000-0000-0000-000000000301', 'with', now(), 'main', 'h1', ARRAY['secret/jwt', 'csharp/weak-hash']),
                    ('00000000-0000-0000-0000-000000000302', 'without', now(), 'main', 'h2', ARRAY[]::text[]);
                """,
                Ct);
            await db.GetService<IMigrator>().MigrateAsync(After, Ct);
        }

        await using (var after = database.CreateDbContext())
        {
            var states = await after.Projects.Where(p => p.Id == WithRules).Select(p => p.RuleStates).SingleAsync(Ct);
            var none = await after.Projects.Where(p => p.Id == WithoutRules).Select(p => p.RuleStates).SingleAsync(Ct);

            Assert.Equal(new RuleStates { ["csharp/weak-hash"] = RuleState.Disabled, ["secret/jwt"] = RuleState.Disabled }, states);
            Assert.Empty(none);

            // A rule turned on has no place in the old column: it is dropped on downgrade.
            await after.Database.ExecuteSqlRawAsync(
                """UPDATE projects SET "RuleStates" = "RuleStates" || '{{"csharp/low-cohesion":"Enabled"}}'::jsonb WHERE "Id" = '00000000-0000-0000-0000-000000000301'""",
                Ct);
            await after.GetService<IMigrator>().MigrateAsync(Before, Ct);
        }

        await using var reverted = database.CreateDbContext();
        Assert.Equal(["csharp/weak-hash", "secret/jwt"], (await reverted.LegacyRulesAsync(WithRules, Ct)).DisabledRules);
        Assert.Empty((await reverted.LegacyRulesAsync(WithoutRules, Ct)).DisabledRules);
    }
}
