using Lydius.Worker.Osv;
using Lydius.Worker.Tasks;
using Microsoft.Extensions.Options;

namespace Lydius.Worker;

/// <summary>Runs the OSV advisory sync at startup and then on a schedule.</summary>
internal sealed partial class AdvisorySyncWorker(
    IServiceScopeFactory scopes, IOptions<AdvisorySyncOptions> options, ScheduledTaskReporter reporter, ILogger<AdvisorySyncWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        const string name = ScheduledTaskDefinition.AdvisorySyncName;
        await reporter.RegisterAsync(ScheduledTaskDefinition.AdvisorySync(options.Value.Interval), stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            TimeSpan delay;
            await reporter.StartedAsync(name, stoppingToken);
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var results = await scope.ServiceProvider.GetRequiredService<AdvisorySyncService>().SyncAllAsync(stoppingToken);
                delay = options.Value.Interval;
                await reporter.SucceededAsync(name, Summarize(results), delay, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                // Network blips, OSV hiccups or a database that is not migrated yet: try again later.
                delay = options.Value.RetryDelay;
                LogSyncFailed(logger, ex, delay);
                await reporter.FailedAsync(name, ex, delay, stoppingToken);
            }

            await reporter.WaitForNextRunAsync(name, delay, stoppingToken);
        }
    }

    internal static string Summarize(IReadOnlyList<SyncResult> results) =>
        results.Count == 0
            ? "No ecosystems to sync."
            : string.Join("; ", results.Select(r =>
            {
                var baseText = $"{r.Ecosystem}: {r.AdvisoriesWritten} advisories written ({(r.WasFullSync ? "full" : "incremental")} sync)";
                if (r.ProjectsUpdated == 0)
                {
                    return baseText;
                }

                var projWord = r.ProjectsUpdated == 1 ? "project" : "projects";
                var advWord = r.NewProjectAdvisories == 1 ? "new advisory" : "new advisories";
                return $"{baseText}, {r.ProjectsUpdated} {projWord} updated ({r.NewProjectAdvisories} {advWord})";
            }));

    [LoggerMessage(Level = LogLevel.Error, Message = "Advisory sync failed; retrying in {Delay}")]
    private static partial void LogSyncFailed(ILogger logger, Exception exception, TimeSpan delay);
}
