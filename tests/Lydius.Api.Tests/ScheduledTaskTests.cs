using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Lydius.Api.Live;
using Lydius.Api.Tasks;
using Lydius.Data;
using Lydius.Data.Entities;
using Lydius.Testing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lydius.Api.Tests;

/// <summary>The worker's scheduled tasks on the dashboard: who reads them and how the worker's changes reach the live hub (ADR 0066).</summary>
public sealed class ScheduledTaskTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    private static readonly Uri TasksUrl = new("/api/tasks", UriKind.Relative);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<string> SeedTaskAsync(ScheduledTaskStatus status = ScheduledTaskStatus.Idle, ScheduledTaskOutcome? outcome = ScheduledTaskOutcome.Succeeded)
    {
        var name = $"task-{Guid.NewGuid():N}";
        await using var db = server.Database.CreateDbContext();
        db.ScheduledTasks.Add(new ScheduledTask
        {
            Name = name,
            Title = $"Title {name}",
            Description = "Does something.",
            Status = status,
            IntervalSeconds = 3600,
            LastStartedAt = new DateTimeOffset(2030, 6, 1, 12, 0, 0, TimeSpan.Zero),
            LastFinishedAt = new DateTimeOffset(2030, 6, 1, 12, 1, 0, TimeSpan.Zero),
            LastOutcome = outcome,
            LastSummary = "3 advisories written",
            LastError = outcome == ScheduledTaskOutcome.Failed ? "boom" : null,
            NextRunAt = new DateTimeOffset(2030, 6, 1, 13, 1, 0, TimeSpan.Zero),
            UpdatedAt = new DateTimeOffset(2030, 6, 1, 12, 1, 0, TimeSpan.Zero),
        });
        await db.SaveChangesAsync(Ct);
        return name;
    }

    [Fact]
    public async Task Signed_in_admins_read_the_tasks()
    {
        var name = await SeedTaskAsync(ScheduledTaskStatus.Running, ScheduledTaskOutcome.Failed);
        var (_, user) = await server.CreateSignedInUserAsync(isAdmin: true);
        using (user)
        {
            var response = await user.GetAsync(TasksUrl, Ct);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var tasks = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
            var task = tasks.EnumerateArray().Single(t => t.GetProperty("name").GetString() == name);
            Assert.Equal($"Title {name}", task.GetProperty("title").GetString());
            Assert.Equal("Running", task.GetProperty("status").GetString());
            Assert.Equal("Failed", task.GetProperty("lastOutcome").GetString());
            Assert.Equal("boom", task.GetProperty("lastError").GetString());
            Assert.Equal(3600, task.GetProperty("intervalSeconds").GetInt32());
            Assert.Equal("3 advisories written", task.GetProperty("lastSummary").GetString());
        }
    }

    [Fact]
    public async Task A_task_that_never_ran_has_no_outcome()
    {
        var name = await SeedTaskAsync(outcome: null);
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        var tasks = await admin.GetFromJsonAsync<JsonElement>(TasksUrl, Ct);

        var task = tasks.EnumerateArray().Single(t => t.GetProperty("name").GetString() == name);
        Assert.Equal(JsonValueKind.Null, task.GetProperty("lastOutcome").ValueKind);
    }

    [Fact]
    public async Task Signed_in_users_who_are_not_admins_cannot_read_them()
    {
        var (_, user) = await server.CreateSignedInUserAsync(isAdmin: false);
        using (user)
        {
            var response = await user.GetAsync(TasksUrl, Ct);

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
    }

    [Fact]
    public async Task Anonymous_callers_and_project_tokens_cannot_read_them()
    {
        var (_, projectToken) = await server.CreateProjectAsync();
        using var anonymous = server.CreateClient();
        using var ci = server.CreateClient(projectToken);

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(TasksUrl, Ct)).StatusCode);
        Assert.False((await ci.GetAsync(TasksUrl, Ct)).IsSuccessStatusCode);
    }

    [Fact]
    public async Task Admins_can_request_a_manual_run_of_an_idle_task()
    {
        var name = await SeedTaskAsync(ScheduledTaskStatus.Idle);
        var (_, admin) = await server.CreateSignedInUserAsync(isAdmin: true);
        using (admin)
        {
            var response = await admin.PostAsync($"/api/tasks/{name}/run", content: null, Ct);

            Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

            var tasks = await admin.GetFromJsonAsync<JsonElement>(TasksUrl, Ct);
            var task = tasks.EnumerateArray().Single(t => t.GetProperty("name").GetString() == name);
            Assert.NotEqual(JsonValueKind.Null, task.GetProperty("runRequestedAt").ValueKind);
        }
    }

    [Fact]
    public async Task Requesting_a_run_of_a_running_task_is_a_conflict()
    {
        var name = await SeedTaskAsync(ScheduledTaskStatus.Running);
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        var response = await admin.PostAsync($"/api/tasks/{name}/run", content: null, Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Requesting_a_run_of_an_unknown_task_returns_not_found()
    {
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        var response = await admin.PostAsync("/api/tasks/does-not-exist/run", content: null, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Non_admins_cannot_request_a_manual_run()
    {
        var name = await SeedTaskAsync(ScheduledTaskStatus.Idle);
        var (_, user) = await server.CreateSignedInUserAsync(isAdmin: false);
        using var anonymous = server.CreateClient();
        using (user)
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await user.PostAsync($"/api/tasks/{name}/run", null, Ct)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsync($"/api/tasks/{name}/run", null, Ct)).StatusCode);
        }
    }

    [Fact]
    public async Task A_notification_from_the_worker_becomes_a_live_update()
    {
        var hub = new RecordingHub();
        var services = new ServiceCollection().AddLydiusData(server.Database.ConnectionString).BuildServiceProvider();
        await using (services)
        {
            using var listener = new ScheduledTaskListener(
                services.GetRequiredService<IServiceScopeFactory>(),
                new LiveUpdates(hub, NullLogger<LiveUpdates>.Instance),
                NullLogger<ScheduledTaskListener>.Instance);
            await listener.StartAsync(Ct);
            try
            {
                // Right after it connects, the dashboards are told to read the state again.
                await hub.WaitForAsync(1, Ct);

                await using var db = server.Database.CreateDbContext();
                await db.NotifyAsync("advisory-sync", Ct);
                await hub.WaitForAsync(2, Ct);
            }
            finally
            {
                await listener.StopAsync(CancellationToken.None);
            }
        }

        Assert.All(hub.Sent, change => Assert.Equal(new LiveChange(LiveUpdates.TasksKind, null), change));
    }

    /// <summary>Stands in for the SignalR hub and records what is sent to all clients.</summary>
    private sealed class RecordingHub : IHubContext<LiveHub>, IHubClients, IClientProxy
    {
        private readonly List<LiveChange> sent = [];

        public IReadOnlyList<LiveChange> Sent
        {
            get
            {
                lock (sent)
                {
                    return [.. sent];
                }
            }
        }

        public IHubClients Clients => this;

        public IGroupManager Groups => throw new NotSupportedException();

        public IClientProxy All => this;

        public async Task WaitForAsync(int count, CancellationToken ct)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(15));
            while (Sent.Count < count)
            {
                await Task.Delay(25, timeout.Token);
            }
        }

        public Task SendCoreAsync(string method, object?[] args, CancellationToken cancellationToken = default)
        {
            Assert.Equal(LiveUpdates.ChangedMethod, method);
            lock (sent)
            {
                sent.Add((LiveChange)args.Single()!);
            }

            return Task.CompletedTask;
        }

        public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => throw new NotSupportedException();

        public IClientProxy Client(string connectionId) => throw new NotSupportedException();

        IClientProxy IHubClients<IClientProxy>.Clients(IReadOnlyList<string> connectionIds) => throw new NotSupportedException();

        public IClientProxy Group(string groupName) => throw new NotSupportedException();

        public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => throw new NotSupportedException();

        IClientProxy IHubClients<IClientProxy>.Groups(IReadOnlyList<string> groupNames) => throw new NotSupportedException();

        public IClientProxy User(string userId) => throw new NotSupportedException();

        public IClientProxy Users(IReadOnlyList<string> userIds) => throw new NotSupportedException();
    }
}
