using Lydius.Api.Auth;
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
                    t.UpdatedAt))
                .ToListAsync(ct);
            return Results.Ok(tasks);
        });

        return routes;
    }
}
