using Lydius.Data;
using Lydius.Worker.Tasks;
using Microsoft.Extensions.Options;

namespace Lydius.Worker;

/// <summary>Periodically removes expired branches (ADR 0061), expired historical analyses and unreferenced snapshots and content blobs.</summary>
internal sealed partial class RetentionWorker(
    IServiceScopeFactory scopes, IOptions<RetentionOptions> options, ScheduledTaskReporter reporter, TimeProvider time, ILogger<RetentionWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        const string name = ScheduledTaskDefinition.RetentionName;
        await reporter.RegisterAsync(ScheduledTaskDefinition.Retention(options.Value.Interval), stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            TimeSpan delay;
            await reporter.StartedAsync(name, stoppingToken);
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var result = await scope.ServiceProvider.GetRequiredService<RetentionCleanupService>().CleanAsync(stoppingToken);
                if (result.DeletedBranches > 0 || result.DeletedAnalyses > 0 || result.DeletedDependencySnapshots > 0 || result.DeletedContentBlobs > 0)
                {
                    LogCleaned(logger, result.DeletedBranches, result.DeletedAnalyses, result.DeletedDependencySnapshots, result.DeletedContentBlobs);
                }

                delay = options.Value.Interval;
                await reporter.SucceededAsync(
                    name,
                    $"Removed {result.DeletedBranches} branches, {result.DeletedAnalyses} analyses, {result.DeletedDependencySnapshots} dependency snapshots and {result.DeletedContentBlobs} content blobs.",
                    delay,
                    stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                delay = options.Value.RetryDelay;
                LogCleanupFailed(logger, ex, delay);
                await reporter.FailedAsync(name, ex, delay, stoppingToken);
            }

            await Task.Delay(delay, time, stoppingToken);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Retention cleanup removed {Branches} expired branches, {Analyses} expired analyses, {Snapshots} unreferenced dependency snapshots and {Blobs} content blobs")]
    private static partial void LogCleaned(ILogger logger, int branches, int analyses, int snapshots, int blobs);

    [LoggerMessage(Level = LogLevel.Error, Message = "Retention cleanup failed; retrying in {Delay}")]
    private static partial void LogCleanupFailed(ILogger logger, Exception exception, TimeSpan delay);
}
