using Microsoft.EntityFrameworkCore;

namespace Lydius.Data;

/// <summary>
/// The PostgreSQL channel the worker uses to tell the API that a scheduled task changed (ADR 0066). The payload is only
/// the task's name; the API reads the state from the database.
/// </summary>
public static class ScheduledTaskNotifications
{
    public const string Channel = "lydius_tasks";

    /// <summary>Sends a <c>NOTIFY</c> on <see cref="Channel"/>. Call it after saving the change, so listeners read the new state.</summary>
    public static async Task NotifyAsync(this LydiusDbContext db, string taskName, CancellationToken ct = default)
    {
        await db.Database.ExecuteSqlAsync($"SELECT pg_notify({Channel}, {taskName})", ct);
    }
}
