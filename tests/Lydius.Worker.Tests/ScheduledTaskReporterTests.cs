using Lydius.Data;
using Lydius.Data.Entities;
using Lydius.Testing;
using Lydius.Worker.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Npgsql;

namespace Lydius.Worker.Tests;

/// <summary>What the worker records about its scheduled tasks, and the notification the API listens for (ADR 0066).</summary>
public sealed class ScheduledTaskReporterTests(PostgresDatabase database) : IClassFixture<PostgresDatabase>, IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2030, 6, 1, 12, 0, 0, TimeSpan.Zero);

    private static readonly ScheduledTaskDefinition Definition = ScheduledTaskDefinition.AdvisorySync(TimeSpan.FromHours(1));

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly FakeTimeProvider time = new(Now);

    private ServiceProvider? services;

    public async ValueTask InitializeAsync()
    {
        await using (var db = database.CreateDbContext())
        {
            await db.ScheduledTasks.ExecuteDeleteAsync(Ct);
        }

        services = new ServiceCollection().AddLydiusData(database.ConnectionString).BuildServiceProvider();
    }

    public async ValueTask DisposeAsync()
    {
        if (services is not null)
        {
            await services.DisposeAsync();
        }
    }

    private ScheduledTaskReporter CreateReporter() =>
        new(services!.GetRequiredService<IServiceScopeFactory>(), time, NullLogger<ScheduledTaskReporter>.Instance);

    private async Task<ScheduledTask> ReadAsync()
    {
        await using var db = database.CreateDbContext();
        return await db.ScheduledTasks.AsNoTracking().SingleAsync(t => t.Name == Definition.Name, Ct);
    }

    [Fact]
    public async Task Registering_lists_the_task_as_waiting()
    {
        await CreateReporter().RegisterAsync(Definition, Ct);

        var task = await ReadAsync();
        Assert.Equal("Advisory sync", task.Title);
        Assert.Equal(3600, task.IntervalSeconds);
        Assert.Equal(ScheduledTaskStatus.Idle, task.Status);
        Assert.Null(task.LastOutcome);
        Assert.Null(task.LastStartedAt);
    }

    [Fact]
    public async Task A_successful_run_is_recorded_from_start_to_finish()
    {
        var reporter = CreateReporter();
        await reporter.RegisterAsync(Definition, Ct);

        await reporter.StartedAsync(Definition.Name, Ct);
        var running = await ReadAsync();
        Assert.Equal(ScheduledTaskStatus.Running, running.Status);
        Assert.Equal(Now, running.LastStartedAt);
        Assert.Null(running.NextRunAt);

        time.Advance(TimeSpan.FromMinutes(2));
        await reporter.SucceededAsync(Definition.Name, "NuGet: 3 advisories written", TimeSpan.FromHours(1), Ct);

        var finished = await ReadAsync();
        Assert.Equal(ScheduledTaskStatus.Idle, finished.Status);
        Assert.Equal(ScheduledTaskOutcome.Succeeded, finished.LastOutcome);
        Assert.Equal("NuGet: 3 advisories written", finished.LastSummary);
        Assert.Null(finished.LastError);
        Assert.Equal(Now.AddMinutes(2), finished.LastFinishedAt);
        Assert.Equal(Now.AddMinutes(2).AddHours(1), finished.NextRunAt);
    }

    [Fact]
    public async Task A_failed_run_keeps_the_error_and_the_retry_time()
    {
        var reporter = CreateReporter();
        await reporter.RegisterAsync(Definition, Ct);
        await reporter.StartedAsync(Definition.Name, Ct);

        await reporter.FailedAsync(Definition.Name, new HttpRequestException("OSV is down"), TimeSpan.FromMinutes(5), Ct);

        var task = await ReadAsync();
        Assert.Equal(ScheduledTaskStatus.Idle, task.Status);
        Assert.Equal(ScheduledTaskOutcome.Failed, task.LastOutcome);
        Assert.Equal("HttpRequestException: OSV is down", task.LastError);
        Assert.Null(task.LastSummary);
        Assert.Equal(Now.AddMinutes(5), task.NextRunAt);
    }

    [Fact]
    public async Task A_success_after_a_failure_clears_the_error()
    {
        var reporter = CreateReporter();
        await reporter.RegisterAsync(Definition, Ct);
        await reporter.FailedAsync(Definition.Name, new InvalidOperationException("boom"), TimeSpan.FromMinutes(5), Ct);

        await reporter.SucceededAsync(Definition.Name, "ok", TimeSpan.FromHours(1), Ct);

        var task = await ReadAsync();
        Assert.Equal(ScheduledTaskOutcome.Succeeded, task.LastOutcome);
        Assert.Null(task.LastError);
    }

    [Fact]
    public async Task Long_errors_are_cut_to_fit()
    {
        var reporter = CreateReporter();
        await reporter.RegisterAsync(Definition, Ct);

        await reporter.FailedAsync(Definition.Name, new InvalidOperationException(new string('x', 5000)), TimeSpan.FromMinutes(5), Ct);

        var task = await ReadAsync();
        Assert.Equal(ScheduledTask.MaxErrorLength, task.LastError!.Length);
    }

    [Fact]
    public async Task A_run_cut_short_by_a_restart_shows_as_failed()
    {
        await CreateReporter().StartedAsyncAfterRegisterAsync(Definition, Ct);

        // The worker starts again: a new reporter registers the task.
        await CreateReporter().RegisterAsync(Definition, Ct);

        var task = await ReadAsync();
        Assert.Equal(ScheduledTaskStatus.Idle, task.Status);
        Assert.Equal(ScheduledTaskOutcome.Failed, task.LastOutcome);
        Assert.Equal(ScheduledTaskReporter.InterruptedMessage, task.LastError);
    }

    [Fact]
    public async Task Every_change_notifies_listeners_with_the_task_name()
    {
        await using var listener = new NpgsqlConnection(database.ConnectionString);
        await listener.OpenAsync(Ct);
        var received = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        listener.Notification += (_, e) =>
        {
            if (e.Channel == ScheduledTaskNotifications.Channel)
            {
                received.TrySetResult(e.Payload);
            }
        };
        await using (var listen = new NpgsqlCommand($"LISTEN {ScheduledTaskNotifications.Channel}", listener))
        {
            await listen.ExecuteNonQueryAsync(Ct);
        }

        var reporter = CreateReporter();
        await reporter.RegisterAsync(Definition, Ct);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        await listener.WaitAsync(timeout.Token);

        Assert.Equal(Definition.Name, await received.Task.WaitAsync(timeout.Token));
    }

    [Fact]
    public async Task Requesting_a_run_wakes_the_waiting_task_and_starting_clears_the_flag()
    {
        var reporter = CreateReporter();
        await reporter.RegisterAsync(Definition, Ct);
        await using (var db = database.CreateDbContext())
        {
            var row = await db.ScheduledTasks.SingleAsync(t => t.Name == Definition.Name, Ct);
            row.RunRequestedAt = Now;
            await db.SaveChangesAsync(Ct);
        }

        var waiting = reporter.WaitForNextRunAsync(Definition.Name, TimeSpan.FromHours(12), Ct);
        Assert.False(waiting.IsCompleted);

        reporter.RequestRun(Definition.Name);
        await waiting.WaitAsync(TimeSpan.FromSeconds(5), Ct);

        await reporter.StartedAsync(Definition.Name, Ct);
        var started = await ReadAsync();
        Assert.Null(started.RunRequestedAt);
    }

    [Fact]
    public async Task Run_listener_wakes_tasks_from_notifications_and_pending_rows()
    {
        var reporter = CreateReporter();
        await reporter.RegisterAsync(Definition, Ct);

        // Pending request present before the listener starts.
        await using (var db = database.CreateDbContext())
        {
            var row = await db.ScheduledTasks.SingleAsync(t => t.Name == Definition.Name, Ct);
            row.RunRequestedAt = Now;
            await db.SaveChangesAsync(Ct);
        }

        using var listener = new ScheduledTaskRunListener(
            services!.GetRequiredService<IServiceScopeFactory>(),
            reporter,
            NullLogger<ScheduledTaskRunListener>.Instance);
        await listener.StartAsync(Ct);
        try
        {
            await reporter.WaitForNextRunAsync(Definition.Name, TimeSpan.FromHours(12), Ct)
                .WaitAsync(TimeSpan.FromSeconds(10), Ct);
            await reporter.StartedAsync(Definition.Name, Ct);
            await reporter.SucceededAsync(Definition.Name, "ok", TimeSpan.FromHours(1), Ct);

            // Live notification while the listener is running.
            var waiting = reporter.WaitForNextRunAsync(Definition.Name, TimeSpan.FromHours(12), Ct);
            await using (var db = database.CreateDbContext())
            {
                await db.NotifyRunRequestedAsync(Definition.Name, Ct);
            }

            await waiting.WaitAsync(TimeSpan.FromSeconds(10), Ct);
            Assert.True(waiting.IsCompletedSuccessfully);
        }
        finally
        {
            await listener.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task Reporting_never_throws_when_the_database_is_unreachable()
    {
        await using var broken = new ServiceCollection()
            .AddLydiusData("Host=127.0.0.1;Port=1;Username=x;Password=x;Database=x;Timeout=1")
            .BuildServiceProvider();
        var reporter = new ScheduledTaskReporter(
            broken.GetRequiredService<IServiceScopeFactory>(), time, NullLogger<ScheduledTaskReporter>.Instance);

        var exception = await Record.ExceptionAsync(async () =>
        {
            await reporter.RegisterAsync(Definition, Ct);
            await reporter.StartedAsync(Definition.Name, Ct);
            await reporter.SucceededAsync(Definition.Name, "ok", TimeSpan.FromHours(1), Ct);
            await reporter.FailedAsync(Definition.Name, new InvalidOperationException("boom"), TimeSpan.FromHours(1), Ct);
        });

        Assert.Null(exception);
    }
}

internal static class ScheduledTaskReporterTestExtensions
{
    public static async Task StartedAsyncAfterRegisterAsync(this ScheduledTaskReporter reporter, ScheduledTaskDefinition definition, CancellationToken ct)
    {
        await reporter.RegisterAsync(definition, ct);
        await reporter.StartedAsync(definition.Name, ct);
    }
}
