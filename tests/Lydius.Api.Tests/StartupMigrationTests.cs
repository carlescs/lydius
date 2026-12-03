using Lydius.Data;
using Lydius.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Tests;

/// <summary>The API brings an empty database up to date before it serves, in any environment (ADR 0011).</summary>
public sealed class StartupMigrationTests : IAsyncLifetime
{
    private readonly PostgresDatabase database = new() { Migrate = false };

    public ValueTask InitializeAsync() => database.InitializeAsync();

    public ValueTask DisposeAsync() => database.DisposeAsync();

    [Fact]
    public async Task Startup_applies_all_migrations()
    {
        await using var factory = new MigratingFactory(database.ConnectionString, migrateOnStartup: null);
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative), TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        await using var db = database.CreateDbContext();
        Assert.Empty(await db.Database.GetPendingMigrationsAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Startup_leaves_the_database_alone_when_turned_off()
    {
        await using var factory = new MigratingFactory(database.ConnectionString, migrateOnStartup: false);
        using var client = factory.CreateClient();

        await client.GetAsync(new Uri("/health/live", UriKind.Relative), TestContext.Current.CancellationToken);

        await using var db = database.CreateDbContext();
        Assert.Empty(await db.Database.GetAppliedMigrationsAsync(TestContext.Current.CancellationToken));
    }

    /// <summary>Production environment, so nothing Development-only is what migrates.</summary>
    private sealed class MigratingFactory(string connectionString, bool? migrateOnStartup) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("ConnectionStrings:Lydius", connectionString);
            builder.UseSetting("Lydius:AdminApiKey", "test-admin-key");
            if (migrateOnStartup is { } value)
            {
                builder.UseSetting("Lydius:MigrateOnStartup", value ? "true" : "false");
            }
        }
    }
}
