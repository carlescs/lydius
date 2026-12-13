using Lydius.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Lydius.Worker.Tasks;

/// <summary>
/// Listens on the PostgreSQL channel the API notifies when an admin asks to run a scheduled task now, and wakes the
/// task's worker loop through <see cref="ScheduledTaskReporter"/>.
/// </summary>
internal sealed partial class ScheduledTaskRunListener(
    IServiceScopeFactory scopes, ScheduledTaskReporter reporter, ILogger<ScheduledTaskRunListener> logger) : BackgroundService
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
        connection.Notification += (_, e) =>
        {
            if (e.Channel == ScheduledTaskNotifications.RunRequestsChannel && !string.IsNullOrEmpty(e.Payload))
            {
                reporter.RequestRun(e.Payload);
            }
        };

        await using (var listen = new NpgsqlCommand($"LISTEN {ScheduledTaskNotifications.RunRequestsChannel}", connection))
        {
            await listen.ExecuteNonQueryAsync(ct);
        }

        // Requests sent while we were offline or reconnecting are still flagged on the row.
        await TriggerPendingAsync(ct);

        while (!ct.IsCancellationRequested)
        {
            await connection.WaitAsync(ct);
        }
    }

    private async Task TriggerPendingAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LydiusDbContext>();
        var pending = await db.ScheduledTasks
            .AsNoTracking()
            .Where(t => t.RunRequestedAt != null)
            .Select(t => t.Name)
            .ToListAsync(ct);

        foreach (var name in pending)
        {
            reporter.RequestRun(name);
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
            KeepAlive = 30,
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

    [LoggerMessage(Level = LogLevel.Warning, Message = "Listening for scheduled task run requests failed; retrying in {Delay}")]
    private static partial void LogListenFailed(ILogger logger, Exception exception, TimeSpan delay);
}
