using Lydius.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Lydius.Testing;

/// <summary>
/// A throwaway PostgreSQL database with all migrations applied, dropped on dispose.
/// Server: <c>LYDIUS_TEST_POSTGRES</c> (a connection string), or the local compose database by default.
/// Start one with <c>docker compose -f deploy/docker-compose.yml up -d postgres</c>.
/// </summary>
public sealed class PostgresDatabase : IAsyncLifetime
{
    private const string DefaultServer = "Host=localhost;Port=5432;Username=lydius;Password=lydius;Database=postgres";

    private readonly string serverConnectionString =
        Environment.GetEnvironmentVariable("LYDIUS_TEST_POSTGRES") is { Length: > 0 } configured ? configured : DefaultServer;

    private readonly string databaseName = $"lydius_test_{Guid.NewGuid():N}";

    public string ConnectionString => new NpgsqlConnectionStringBuilder(serverConnectionString) { Database = databaseName }.ConnectionString;

    public LydiusDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<LydiusDbContext>().UseNpgsql(ConnectionString).Options);

    public async ValueTask InitializeAsync()
    {
        try
        {
            await using var context = CreateDbContext();
            await context.Database.MigrateAsync(); // creates the database too
        }
        catch (NpgsqlException ex)
        {
            throw new InvalidOperationException(
                "These tests need PostgreSQL. Run `docker compose -f deploy/docker-compose.yml up -d postgres` "
                + "or set LYDIUS_TEST_POSTGRES to a connection string for a server where the user may create databases.",
                ex);
        }
    }

    public async ValueTask DisposeAsync()
    {
        NpgsqlConnection.ClearAllPools();
        await using var connection = new NpgsqlConnection(serverConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{databaseName}\" WITH (FORCE)", connection);
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>Deletes all rows, for tests that share one database.</summary>
    public async Task ResetAsync()
    {
        await using var context = CreateDbContext();
        await context.Database.ExecuteSqlRawAsync(
            "TRUNCATE advisory_packages, advisories, advisory_sync_states, projects RESTART IDENTITY CASCADE");
    }
}
