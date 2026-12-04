using System.Security.Claims;
using Lydius.Core.Contracts;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Issues;

/// <summary>Result of dismissing or reopening an issue.</summary>
internal enum DismissalOutcome
{
    Done,
    NotFound,
    InvalidComment,
}

/// <summary>
/// Dismisses issues (false positive or won't fix) and reopens them (ADR 0032). The issue is the one of the finding's
/// branch with the finding's fingerprint. Dismissed issues are left out of open issue lists and never fail the
/// quality gate; the branch's next analysis honours the change, earlier analyses keep their result.
/// </summary>
internal sealed class IssueDismissals(LydiusDbContext db, TimeProvider time)
{
    public const string AdminKeyActor = "admin key";

    /// <summary>The dismissal of an issue, or null while it is not dismissed.</summary>
    public static IssueDismissal? From(Issue issue) =>
        new DismissalRow(issue.Status, issue.DismissalComment, issue.DismissedBy, issue.DismissedAt).ToContract();

    /// <summary>Who is acting: the signed-in user or token owner's name, or the admin key.</summary>
    public static string Actor(ClaimsPrincipal principal) =>
        principal.FindFirstValue(ClaimTypes.Name) is { Length: > 0 } name ? name : AdminKeyActor;

    /// <summary>Dismisses the issue of <paramref name="findingId"/>; <paramref name="projectId"/>, when given, must own it.</summary>
    public async Task<(DismissalOutcome Outcome, IssueDismissal? Dismissal)> DismissAsync(
        long findingId, Guid? projectId, DismissalReason reason, string? comment, string actor, CancellationToken ct)
    {
        comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        if (comment?.Length > Issue.MaxDismissalCommentLength)
        {
            return (DismissalOutcome.InvalidComment, null);
        }

        var issue = await FindAsync(findingId, projectId, ct);
        if (issue is null)
        {
            return (DismissalOutcome.NotFound, null);
        }

        issue.Status = reason == DismissalReason.FalsePositive ? IssueStatus.FalsePositive : IssueStatus.WontFix;
        // To the microsecond, as PostgreSQL stores it, so the answer matches what later reads return.
        var now = time.GetUtcNow();
        issue.DismissedAt = now.AddTicks(-(now.Ticks % 10));
        issue.DismissedBy = actor.Length > 200 ? actor[..200] : actor;
        issue.DismissalComment = comment;
        await db.SaveChangesAsync(ct);
        return (DismissalOutcome.Done, From(issue));
    }

    /// <summary>
    /// Reopens the issue of <paramref name="findingId"/>: open again if the branch's latest analysis reports it, fixed
    /// by that analysis if not. Reopening an issue that is not dismissed changes nothing.
    /// </summary>
    public async Task<DismissalOutcome> ReopenAsync(long findingId, Guid? projectId, CancellationToken ct)
    {
        var issue = await FindAsync(findingId, projectId, ct);
        if (issue is null)
        {
            return DismissalOutcome.NotFound;
        }

        if (issue.Status is IssueStatus.FalsePositive or IssueStatus.WontFix)
        {
            var latest = await db.Analyses
                .Where(a => a.BranchId == issue.BranchId)
                .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
                .Select(a => new { a.Id, Reports = a.Findings.Any(f => f.Fingerprint == issue.Fingerprint) })
                .FirstAsync(ct);
            issue.Status = latest.Reports ? IssueStatus.Open : IssueStatus.Fixed;
            issue.FixedInAnalysisId = latest.Reports ? null : latest.Id;
            issue.DismissedAt = null;
            issue.DismissedBy = null;
            issue.DismissalComment = null;
            await db.SaveChangesAsync(ct);
        }

        return DismissalOutcome.Done;
    }

    private Task<Issue?> FindAsync(long findingId, Guid? projectId, CancellationToken ct) =>
        db.Findings
            .Where(f => f.Id == findingId)
            .Join(db.Analyses, f => f.AnalysisId, a => a.Id, (f, a) => new { f.Fingerprint, a.BranchId })
            .Join(db.Issues, x => new { x.BranchId, x.Fingerprint }, i => new { i.BranchId, i.Fingerprint }, (_, i) => i)
            .Where(i => projectId == null || i.ProjectId == projectId)
            .SingleOrDefaultAsync(ct);
}

/// <summary>An issue's dismissal columns, as read from the database.</summary>
internal sealed record DismissalRow(IssueStatus Status, string? Comment, string? By, DateTimeOffset? At)
{
    public IssueDismissal? ToContract() => Status switch
    {
        IssueStatus.FalsePositive => new(DismissalReason.FalsePositive, Comment, By ?? IssueDismissals.AdminKeyActor, At ?? DateTimeOffset.UnixEpoch),
        IssueStatus.WontFix => new(DismissalReason.WontFix, Comment, By ?? IssueDismissals.AdminKeyActor, At ?? DateTimeOffset.UnixEpoch),
        _ => null,
    };
}
