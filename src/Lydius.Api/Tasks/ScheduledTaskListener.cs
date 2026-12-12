using Lydius.Api.Live;
using Lydius.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Lydius.Api.Tasks;

/// <summary>
/// Listens on the PostgreSQL channel the worker notifies when a scheduled task changes (ADR 0066) and tells the
/// connected dashboards, which reload the list through the API. Nothing travels in the event; a burst of notifications
/// becomes one live update.
/// </summary>
internal sealed partial class ScheduledTaskListener(
    IServiceScopeFactory scopes, LiveUpdates live, ILogger<ScheduledTaskListener> logger) : BackgroundService
{
    internal static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ListenAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // The database is restarting or not reachable yet: try again, the dashboards refresh when we are back.
                LogListenFailed(logger, ex, RetryDelay);
            }

            try
            {
                await Task.Delay(RetryDelay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task ListenAsync(CancellationToken ct)
    {
        await using var connection = await OpenAsync(ct);
        var notified = false;
        connection.Notification += (_, e) =>
        {
            if (e.Channel == ScheduledTaskNotifications.Channel)
            {
                notified = true;
            }
        };

        await using (var listen = new NpgsqlCommand($"LISTEN {ScheduledTaskNotifications.Channel}", connection))
        {
            await listen.ExecuteNonQueryAsync(ct);
        }

        // Notifications sent while we were not listening are lost: have the dashboards read the state again.
        await live.PublishAsync(LiveUpdates.TasksKind);
        while (!ct.IsCancellationRequested)
        {
            // Returns after a notification, which also raised the event above.
            await connection.WaitAsync(ct);
            if (notified)
            {
                notified = false;
                await live.PublishAsync(LiveUpdates.TasksKind);
            }
        }
    }

    private async Task<NpgsqlConnection> OpenAsync(CancellationToken ct)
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

    [LoggerMessage(Level = LogLevel.Warning, Message = "Listening for scheduled task changes failed; retrying in {Delay}")]
    private static partial void LogListenFailed(ILogger logger, Exception exception, TimeSpan delay);
}
