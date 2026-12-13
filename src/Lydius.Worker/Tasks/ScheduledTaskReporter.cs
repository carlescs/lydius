using System.Collections.Concurrent;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Worker.Tasks;

/// <summary>
/// Records what the worker's scheduled tasks are doing in the database and tells the API through PostgreSQL
/// <c>NOTIFY</c> (ADR 0066). Reporting never throws: a task must not fail because its state could not be saved.
/// </summary>
internal sealed partial class ScheduledTaskReporter(IServiceScopeFactory scopes, TimeProvider time, ILogger<ScheduledTaskReporter> logger)
{
    public const string InterruptedMessage = "The worker stopped while this task was running.";

    private readonly ConcurrentDictionary<string, ScheduledTaskDefinition> definitions = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, SemaphoreSlim> runSignals = new(StringComparer.Ordinal);

    /// <summary>Wakes a waiting worker loop so the task runs now instead of waiting for its next scheduled time.</summary>
    public void RequestRun(string name)
    {
        var signal = SignalFor(name);
        if (signal.CurrentCount == 0)
        {
            try
            {
                signal.Release();
            }
            catch (SemaphoreFullException)
            {
                // Already signalled; one pending wakeup is enough.
            }
        }
    }

    /// <summary>Waits until <paramref name="delay"/> elapses or <see cref="RequestRun"/> wakes <paramref name="name"/>.</summary>
    public async Task WaitForNextRunAsync(string name, TimeSpan delay, CancellationToken ct)
    {
        var signal = SignalFor(name);
        using var delayCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var delayTask = Task.Delay(delay, time, delayCts.Token);
        var signalTask = signal.WaitAsync(ct);
        var completed = await Task.WhenAny(delayTask, signalTask);
        if (completed == signalTask)
        {
            await delayCts.CancelAsync();
            await signalTask;
        }
        else
        {
            await delayTask;
        }
    }

    private SemaphoreSlim SignalFor(string name) => runSignals.GetOrAdd(name, _ => new SemaphoreSlim(0, 1));

    /// <summary>Adds the task to the list, and marks a run that was cut short by a worker restart as failed.</summary>
    public async Task RegisterAsync(ScheduledTaskDefinition definition, CancellationToken ct)
    {
        definitions[definition.Name] = definition;
        await UpdateAsync(definition.Name, task =>
        {
            if (task.Status == ScheduledTaskStatus.Running)
            {
                task.Status = ScheduledTaskStatus.Idle;
                task.LastOutcome = ScheduledTaskOutcome.Failed;
                task.LastError = InterruptedMessage;
                task.LastFinishedAt = task.UpdatedAt;
            }

            task.NextRunAt = null;
        }, ct);
    }

    public Task StartedAsync(string name, CancellationToken ct)
    {
        var signal = SignalFor(name);
        while (signal.CurrentCount > 0)
        {
            signal.Wait(0, CancellationToken.None);
        }

        return UpdateAsync(name, task =>
        {
            task.Status = ScheduledTaskStatus.Running;
            task.LastStartedAt = time.GetUtcNow();
            task.NextRunAt = null;
            task.RunRequestedAt = null;
        }, ct);
    }

    public Task SucceededAsync(string name, string? summary, TimeSpan nextRunIn, CancellationToken ct) =>
        UpdateAsync(name, task =>
        {
            Finish(task, nextRunIn);
            task.LastOutcome = ScheduledTaskOutcome.Succeeded;
            task.LastSummary = Truncate(summary, ScheduledTask.MaxSummaryLength);
            task.LastError = null;
        }, ct);

    public Task FailedAsync(string name, Exception error, TimeSpan nextRunIn, CancellationToken ct) =>
        UpdateAsync(name, task =>
        {
            Finish(task, nextRunIn);
            task.LastOutcome = ScheduledTaskOutcome.Failed;
            task.LastSummary = null;
            task.LastError = Truncate($"{error.GetType().Name}: {error.Message}", ScheduledTask.MaxErrorLength);
        }, ct);

    private void Finish(ScheduledTask task, TimeSpan nextRunIn)
    {
        var now = time.GetUtcNow();
        task.Status = ScheduledTaskStatus.Idle;
        task.LastFinishedAt = now;
        task.NextRunAt = now + nextRunIn;
    }

    private async Task UpdateAsync(string name, Action<ScheduledTask> change, CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<LydiusDbContext>();
            var definition = definitions[name];
            var task = await db.ScheduledTasks.FirstOrDefaultAsync(t => t.Name == name, ct);
            if (task is null)
            {
                task = new ScheduledTask { Name = name };
                db.ScheduledTasks.Add(task);
            }

            // Title, description and interval follow the worker's configuration.
            task.Title = definition.Title;
            task.Description = definition.Description;
            task.IntervalSeconds = (int)Math.Min(int.MaxValue, definition.Interval.TotalSeconds);
            change(task);
            task.UpdatedAt = time.GetUtcNow();
            await db.SaveChangesAsync(ct);
            await db.NotifyAsync(name, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogReportFailed(logger, ex, name);
        }
    }

    private static string? Truncate(string? text, int max) =>
        text is null || text.Length <= max ? text : string.Concat(text.AsSpan(0, max - 1), "…");

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not record the state of task '{Task}'")]
    private static partial void LogReportFailed(ILogger logger, Exception exception, string task);
}
