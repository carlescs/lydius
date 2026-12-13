using Lydius.Api.Auth;
using Lydius.Api.Live;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Tasks;

/// <summary>One scheduled task of the worker, as the tasks page shows it.</summary>
public sealed record ScheduledTaskInfo(
    string Name,
    string Title,
    string Description,
    ScheduledTaskStatus Status,
    int IntervalSeconds,
    DateTimeOffset? LastStartedAt,
    DateTimeOffset? LastFinishedAt,
    ScheduledTaskOutcome? LastOutcome,
    string? LastSummary,
    string? LastError,
    DateTimeOffset? NextRunAt,
    DateTimeOffset? RunRequestedAt,
    DateTimeOffset UpdatedAt);

/// <summary>What the worker's scheduled tasks are doing (ADR 0066). The page reloads when a <c>tasks</c> live update arrives.</summary>
internal static class ScheduledTaskEndpoints
{
    public static IEndpointRouteBuilder MapScheduledTaskEndpoints(this IEndpointRouteBuilder routes)
    {
        var api = routes.MapGroup("").RequireAuthorization(LydiusAuthentication.AdminPolicy);

        api.MapGet("/tasks", async (LydiusDbContext db, CancellationToken ct) =>
        {
            var tasks = await db.ScheduledTasks
                .AsNoTracking()
                .OrderBy(t => t.Title)
                .ThenBy(t => t.Name)
                .Select(t => new ScheduledTaskInfo(
                    t.Name,
                    t.Title,
                    t.Description,
                    t.Status,
                    t.IntervalSeconds,
                    t.LastStartedAt,
                    t.LastFinishedAt,
                    t.LastOutcome,
                    t.LastSummary,
                    t.LastError,
                    t.NextRunAt,
                    t.RunRequestedAt,
                    t.UpdatedAt))
                .ToListAsync(ct);
            return Results.Ok(tasks);
        });

        api.MapPost("/tasks/{name}/run", async (string name, LydiusDbContext db, TimeProvider time, LiveUpdates live, CancellationToken ct) =>
        {
            var task = await db.ScheduledTasks.FirstOrDefaultAsync(t => t.Name == name, ct);
            if (task is null)
            {
                return Results.NotFound();
            }

            if (task.Status == ScheduledTaskStatus.Running)
            {
                return Results.Problem("This task is already running.", statusCode: StatusCodes.Status409Conflict);
            }

            if (task.RunRequestedAt is null)
            {
                var now = time.GetUtcNow();
                task.RunRequestedAt = now;
                task.UpdatedAt = now;
                await db.SaveChangesAsync(ct);
            }

            await db.NotifyRunRequestedAsync(name, ct);
            await live.PublishAsync(LiveUpdates.TasksKind);
            return Results.Accepted();
        });

        return routes;
    }
}
