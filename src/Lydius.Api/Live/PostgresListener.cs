using Lydius.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Lydius.Api.Live;

/// <summary>Opens a dedicated unpooled PostgreSQL connection for <c>LISTEN</c>/<c>NOTIFY</c> background services.</summary>
internal static class PostgresListener
{
    public static async Task<NpgsqlConnection> OpenAsync(IServiceScopeFactory scopes, CancellationToken ct)
    {
        string? connectionString;
        await using (var scope = scopes.CreateAsyncScope())
        {
            connectionString = scope.ServiceProvider.GetRequiredService<LydiusDbContext>().Database.GetConnectionString();
        }

        var builder = new NpgsqlConnectionStringBuilder(connectionString)
        {
            // Dead connections (a proxy, a database restart) are noticed instead of waiting forever.
            KeepAlive = 30,
            // A listening connection must not come from a pool that resets it.
            Pooling = false,
        };
        var connection = new NpgsqlConnection(builder.ConnectionString);
        try
        {
            await connection.OpenAsync(ct);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }
}
