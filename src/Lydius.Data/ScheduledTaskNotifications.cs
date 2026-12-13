using Microsoft.EntityFrameworkCore;

namespace Lydius.Data;

/// <summary>
/// The PostgreSQL channels used to coordinate scheduled tasks between the worker and the API (ADR 0066):
/// <see cref="Channel"/> for worker → API state updates, <see cref="RunRequestsChannel"/> for API → worker manual runs.
/// The payload is only the task's name; the state lives in the database.
/// </summary>
public static class ScheduledTaskNotifications
{
    public const string Channel = "lydius_tasks";

    public const string RunRequestsChannel = "lydius_task_requests";

    /// <summary>Sends a <c>NOTIFY</c> on <see cref="Channel"/>. Call it after saving the change, so listeners read the new state.</summary>
    public static async Task NotifyAsync(this LydiusDbContext db, string taskName, CancellationToken ct = default)
    {
        await db.Database.ExecuteSqlAsync($"SELECT pg_notify({Channel}, {taskName})", ct);
    }

    /// <summary>Sends a <c>NOTIFY</c> on <see cref="RunRequestsChannel"/> so the worker wakes up and runs <paramref name="taskName"/> now.</summary>
    public static async Task NotifyRunRequestedAsync(this LydiusDbContext db, string taskName, CancellationToken ct = default)
    {
        await db.Database.ExecuteSqlAsync($"SELECT pg_notify({RunRequestsChannel}, {taskName})", ct);
    }
}
