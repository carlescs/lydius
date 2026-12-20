using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Data;

/// <summary>
/// Updates a branch's <see cref="Issue"/> lifecycle records for a new analysis, inheriting dismissals from other
/// branches of the project (ADR 0032, 0033).
/// </summary>
public static class IssueLifecycle
{
    public static async Task<HashSet<string>> UpdateAsync(
        LydiusDbContext db,
        Guid projectId,
        Guid branchId,
        Guid analysisId,
        IReadOnlySet<string> currentFingerprints,
        Func<List<Issue>, Task<HashSet<string>>>? getSuspendedAsync,
        CancellationToken ct)
    {
        var issues = await db.Issues
            .Where(i => i.BranchId == branchId)
            .ToDictionaryAsync(i => i.Fingerprint, StringComparer.Ordinal, ct);
        var triaged = new HashSet<string>(StringComparer.Ordinal);

        var unseen = currentFingerprints.Where(fp => !issues.ContainsKey(fp)).ToArray();
        var inherited = await DismissalsElsewhereAsync(db, projectId, branchId, unseen, ct);

        foreach (var fingerprint in currentFingerprints)
        {
            if (issues.TryGetValue(fingerprint, out var issue))
            {
                ApplyExisting(issue, fingerprint, triaged);
            }
            else
            {
                issue = NewIssue(projectId, branchId, analysisId, fingerprint, inherited.GetValueOrDefault(fingerprint));
                if (issue.Status != IssueStatus.Open)
                {
                    triaged.Add(fingerprint);
                }

                db.Issues.Add(issue);
            }

            issue.LastSeenAnalysisId = analysisId;
        }

        var gone = issues.Values
            .Where(i => i.Status == IssueStatus.Open && !currentFingerprints.Contains(i.Fingerprint))
            .ToList();
        var suspended = getSuspendedAsync is not null && gone.Count > 0
            ? await getSuspendedAsync(gone)
            : [];
        foreach (var issue in gone.Where(i => !suspended.Contains(i.Fingerprint)))
        {
            issue.Status = IssueStatus.Fixed;
            issue.FixedInAnalysisId = analysisId;
        }

        return triaged;
    }

    private static void ApplyExisting(Issue issue, string fingerprint, HashSet<string> triaged)
    {
        if (issue.Status is IssueStatus.FalsePositive or IssueStatus.WontFix)
        {
            triaged.Add(fingerprint);
        }
        else if (issue.Status == IssueStatus.Fixed)
        {
            issue.Status = IssueStatus.Open;
            issue.FixedInAnalysisId = null;
        }
    }

    private static async Task<Dictionary<string, Issue>> DismissalsElsewhereAsync(
        LydiusDbContext db, Guid projectId, Guid branchId, string[] fingerprints, CancellationToken ct)
    {
        if (fingerprints.Length == 0)
        {
            return [];
        }

        var dismissed = await db.Issues
            .AsNoTracking()
            .Where(i => i.ProjectId == projectId && i.BranchId != branchId && fingerprints.Contains(i.Fingerprint)
                && (i.Status == IssueStatus.FalsePositive || i.Status == IssueStatus.WontFix))
            .ToListAsync(ct);
        return dismissed
            .GroupBy(i => i.Fingerprint, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.MaxBy(i => i.DismissedAt ?? DateTimeOffset.MinValue)!, StringComparer.Ordinal);
    }

    private static Issue NewIssue(Guid projectId, Guid branchId, Guid analysisId, string fingerprint, Issue? dismissal) => new()
    {
        Id = Guid.CreateVersion7(),
        ProjectId = projectId,
        BranchId = branchId,
        Fingerprint = fingerprint,
        Status = dismissal?.Status ?? IssueStatus.Open,
        FirstSeenAnalysisId = analysisId,
        DismissedAt = dismissal?.DismissedAt,
        DismissedBy = dismissal?.DismissedBy,
        DismissalComment = dismissal?.DismissalComment,
        DismissedInAnalysisId = dismissal?.DismissedInAnalysisId,
    };
}
