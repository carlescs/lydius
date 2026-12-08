using System.Security.Claims;
using Lydius.Core.Contracts;
using Lydius.Data;
using Lydius.Data.Entities;
using Lydius.Api.Analyses;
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
/// Dismisses issues (false positive or won't fix) and reopens them (ADR 0032). A dismissal belongs to the finding's
/// fingerprint in its project: the issues of every branch with that fingerprint change together, so the same code
/// shows the same dismissal in every scan (ADR 0033). Dismissed issues are left out of open issue lists, of every
/// analysis's counts and of its quality gate, which are worked out again when an issue is dismissed or reopened.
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

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var issues = await LockAsync(findingId, projectId, ct);
        if (issues is null)
        {
            return (DismissalOutcome.NotFound, null);
        }

        // To the microsecond, as PostgreSQL stores it, so the answer matches what later reads return.
        var now = time.GetUtcNow();
        foreach (var issue in issues.All)
        {
            issue.Status = reason == DismissalReason.FalsePositive ? IssueStatus.FalsePositive : IssueStatus.WontFix;
            issue.DismissedAt = now.AddTicks(-(now.Ticks % 10));
            issue.DismissedBy = actor.Length > 200 ? actor[..200] : actor;
            issue.DismissalComment = comment;
            issue.DismissedInAnalysisId = issues.AnalysisId;
        }

        await SaveAndRecountAsync(issues, ct);
        await transaction.CommitAsync(ct);
        return (DismissalOutcome.Done, From(issues.Own));
    }

    /// <summary>
    /// Reopens the issue of <paramref name="findingId"/> on every branch: each is open again if its branch's latest
    /// analysis reports it, fixed by that analysis if not. Reopening an issue that is not dismissed changes nothing.
    /// </summary>
    public async Task<DismissalOutcome> ReopenAsync(long findingId, Guid? projectId, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var issues = await LockAsync(findingId, projectId, ct);
        if (issues is null)
        {
            return DismissalOutcome.NotFound;
        }

        var dismissed = issues.All.Where(i => i.Status is IssueStatus.FalsePositive or IssueStatus.WontFix).ToList();
        if (dismissed.Count == 0)
        {
            return DismissalOutcome.Done;
        }

        var branchIds = dismissed.Select(i => i.BranchId).Distinct().ToArray();
        var latest = await db.Analyses
            .Where(a => branchIds.Contains(a.BranchId))
            .GroupBy(a => a.BranchId)
            .Select(g => g.OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
                .Select(a => new { a.BranchId, a.Id, Reports = a.Findings.Any(f => f.Fingerprint == issues.Fingerprint) })
                .First())
            .ToDictionaryAsync(x => x.BranchId, ct);
        foreach (var issue in dismissed)
        {
            var last = latest[issue.BranchId];
            issue.Status = last.Reports ? IssueStatus.Open : IssueStatus.Fixed;
            issue.FixedInAnalysisId = last.Reports ? null : last.Id;
            issue.DismissedAt = null;
            issue.DismissedBy = null;
            issue.DismissalComment = null;
            issue.DismissedInAnalysisId = null;
        }

        await SaveAndRecountAsync(issues, ct);
        await transaction.CommitAsync(ct);
        return DismissalOutcome.Done;
    }

    /// <summary>
    /// The issue of a finding, the analysis that reported the finding, and the issues of every branch of its project
    /// with the same fingerprint.
    /// </summary>
    private sealed record IssueSet(Issue Own, Guid AnalysisId, Guid ProjectId, string Fingerprint, List<Issue> All);

    /// <summary>
    /// Finds the finding's issue and locks every branch of its project the way uploads do, so no upload counts or
    /// inherits a dismissal while it changes.
    /// </summary>
    private async Task<IssueSet?> LockAsync(long findingId, Guid? projectId, CancellationToken ct)
    {
        var own = await db.Findings
            .Where(f => f.Id == findingId)
            .Join(db.Analyses, f => f.AnalysisId, a => a.Id, (f, a) => new { f.Fingerprint, f.AnalysisId, a.BranchId })
            .Join(db.Issues, x => new { x.BranchId, x.Fingerprint }, i => new { i.BranchId, i.Fingerprint }, (x, i) => new { i.Id, x.AnalysisId, i.ProjectId, i.Fingerprint })
            .Where(i => projectId == null || i.ProjectId == projectId)
            .SingleOrDefaultAsync(ct);
        if (own is null)
        {
            return null;
        }

        var branchIds = await db.Branches.Where(b => b.ProjectId == own.ProjectId).Select(b => b.Id).ToListAsync(ct);
        foreach (var branchId in branchIds.Order())
        {
            await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({branchId.ToString()}, 0))", ct);
        }

        var all = await db.Issues.Where(i => i.ProjectId == own.ProjectId && i.Fingerprint == own.Fingerprint).ToListAsync(ct);
        return new IssueSet(all.Single(i => i.Id == own.Id), own.AnalysisId, own.ProjectId, own.Fingerprint, all);
    }

    private async Task SaveAndRecountAsync(IssueSet issues, CancellationToken ct)
    {
        await db.SaveChangesAsync(ct);
        await IssueCounts.RecountAsync(db, issues.ProjectId, issues.Fingerprint, ct);
        await db.SaveChangesAsync(ct);
    }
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
