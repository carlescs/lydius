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
    /// <summary>The most findings dismissed at once.</summary>
    public const int MaxFindings = 500;

    public sealed record DismissRequest(DismissalReason? Reason, string? Comment);

    public sealed record DismissManyRequest(IReadOnlyList<long>? FindingIds, DismissalReason? Reason, string? Comment);

    public static IEndpointRouteBuilder MapIssueDismissalEndpoints(this IEndpointRouteBuilder routes)
    {
        var api = routes.MapGroup("/analyses/{id:guid}/findings/{findingId:long}/dismissal")
            .RequireAuthorization(LydiusAuthentication.ReaderPolicy);

        api.MapPut("", async (Guid id, long findingId, DismissRequest request, HttpContext context, LydiusDbContext db, IssueDismissals dismissals, LiveUpdates live, CancellationToken ct) =>
        {
            if (request.Reason is not { } reason)
            {
                return ReasonMissing();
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

            return ToResult(outcome, dismissal);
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

        // Several findings of the analysis at once, all or none.
        routes.MapPut("/analyses/{id:guid}/findings/dismissals", DismissManyAsync).RequireAuthorization(LydiusAuthentication.ReaderPolicy);

        return routes;
    }

    private static async Task<IResult> DismissManyAsync(
        Guid id, DismissManyRequest request, HttpContext context, LydiusDbContext db, IssueDismissals dismissals, LiveUpdates live, CancellationToken ct)
    {
        if (request.Reason is not { } reason)
        {
            return ReasonMissing();
        }

        var findingIds = request.FindingIds?.Distinct().ToList() ?? [];
        if (findingIds.Count is 0 or > MaxFindings)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["findingIds"] = [$"Choose between 1 and {MaxFindings} findings."] });
        }

        if (await db.Findings.CountAsync(f => f.AnalysisId == id && findingIds.Contains(f.Id), ct) != findingIds.Count)
        {
            return Results.NotFound();
        }

        var (outcome, dismissal) = await dismissals.DismissAsync(findingIds, null, reason, request.Comment, IssueDismissals.Actor(context.User), ct);
        if (outcome == DismissalOutcome.Done)
        {
            await live.PublishAsync(LiveUpdates.IssuesKind);
        }

        return ToResult(outcome, dismissal);
    }

    private static IResult ReasonMissing() =>
        Results.ValidationProblem(new Dictionary<string, string[]> { ["reason"] = ["Give a reason: FalsePositive or WontFix."] });

    private static IResult ToResult(DismissalOutcome outcome, IssueDismissal? dismissal) => outcome switch
    {
        DismissalOutcome.Done => Results.Ok(dismissal),
        DismissalOutcome.InvalidComment => Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["comment"] = [$"The comment can be at most {Issue.MaxDismissalCommentLength} characters long."],
        }),
        _ => Results.NotFound(),
    };
}
