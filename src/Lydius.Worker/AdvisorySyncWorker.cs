using Lydius.Worker.Osv;
using Microsoft.Extensions.Options;

namespace Lydius.Worker;

/// <summary>Runs the OSV advisory sync at startup and then on a schedule.</summary>
internal sealed partial class AdvisorySyncWorker(
    IServiceScopeFactory scopes, IOptions<AdvisorySyncOptions> options, TimeProvider time, ILogger<AdvisorySyncWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            TimeSpan delay;
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<AdvisorySyncService>().SyncAllAsync(stoppingToken);
                delay = options.Value.Interval;
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                // Network blips, OSV hiccups or a database that is not migrated yet: try again later.
                delay = options.Value.RetryDelay;
                LogSyncFailed(logger, ex, delay);
            }

            await Task.Delay(delay, time, stoppingToken);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Advisory sync failed; retrying in {Delay}")]
    private static partial void LogSyncFailed(ILogger logger, Exception exception, TimeSpan delay);
}
