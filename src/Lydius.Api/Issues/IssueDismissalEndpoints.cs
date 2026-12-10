using Lydius.Api.Auth;
using Lydius.Api.Live;
using Lydius.Core.Contracts;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Issues;

/// <summary>
/// Dismissing and reopening a finding's issue from the dashboard (ADR 0032): any signed-in user, or the admin key,
/// as every user may read every project (ADR 0015).
/// </summary>
internal static class IssueDismissalEndpoints
{
    public sealed record DismissRequest(DismissalReason? Reason, string? Comment);

    public static IEndpointRouteBuilder MapIssueDismissalEndpoints(this IEndpointRouteBuilder routes)
    {
        var api = routes.MapGroup("/analyses/{id:guid}/findings/{findingId:long}/dismissal")
            .RequireAuthorization(LydiusAuthentication.ReaderPolicy);

        api.MapPut("", async (Guid id, long findingId, DismissRequest request, HttpContext context, LydiusDbContext db, IssueDismissals dismissals, LiveUpdates live, CancellationToken ct) =>
        {
            if (request.Reason is not { } reason)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["reason"] = ["Give a reason: FalsePositive or WontFix."] });
            }

            if (!await db.Findings.AnyAsync(f => f.Id == findingId && f.AnalysisId == id, ct))
            {
                return Results.NotFound();
            }

            var (outcome, dismissal) = await dismissals.DismissAsync(findingId, null, reason, request.Comment, IssueDismissals.Actor(context.User), ct);
            if (outcome == DismissalOutcome.Done)
            {
                await live.PublishAsync(LiveUpdates.IssuesKind);
            }

            return outcome switch
            {
                DismissalOutcome.Done => Results.Ok(dismissal),
                DismissalOutcome.InvalidComment => Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["comment"] = [$"The comment can be at most {Issue.MaxDismissalCommentLength} characters long."],
                }),
                _ => Results.NotFound(),
            };
        });

        api.MapDelete("", async (Guid id, long findingId, LydiusDbContext db, IssueDismissals dismissals, LiveUpdates live, CancellationToken ct) =>
        {
            if (!await db.Findings.AnyAsync(f => f.Id == findingId && f.AnalysisId == id, ct))
            {
                return Results.NotFound();
            }

            if (await dismissals.ReopenAsync(findingId, null, ct) != DismissalOutcome.Done)
            {
                return Results.NotFound();
            }

            await live.PublishAsync(LiveUpdates.IssuesKind);
            return Results.NoContent();
        });

        return routes;
    }
}
