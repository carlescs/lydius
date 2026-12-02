using Microsoft.Extensions.Options;

namespace Lydius.Worker;

/// <summary>Syncs OSV advisories (NuGet, npm) into PostgreSQL on a schedule. The sync itself arrives in M1.</summary>
internal sealed partial class AdvisorySyncWorker(IOptions<AdvisorySyncOptions> options, ILogger<AdvisorySyncWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.Value.Interval);
        do
        {
            LogSyncSkipped(logger);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Advisory sync is not implemented yet (M1).")]
    private static partial void LogSyncSkipped(ILogger logger);
}
