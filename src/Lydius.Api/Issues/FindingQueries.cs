using Lydius.Core.Findings;
using Lydius.Data;
using Lydius.Data.Entities;

namespace Lydius.Api.Issues;

/// <summary>Filters and order of an analysis's findings, shared by the dashboard and the project issue list.</summary>
internal static class FindingQueries
{
    /// <summary>Keeps the findings that match every filter given; null or empty filters keep everything.</summary>
    /// <param name="pathPrefix">Start of the file path (relative to the scanned directory), e.g. <c>src/Api/</c>.</param>
    public static IQueryable<FindingRecord> Matching(
        this IQueryable<FindingRecord> findings,
        IReadOnlyCollection<Severity>? severities = null,
        IReadOnlyCollection<FindingKind>? kinds = null,
        string? ruleId = null,
        string? pathPrefix = null,
        bool newOnly = false)
    {
        if (severities is { Count: > 0 })
        {
            findings = findings.Where(f => severities.Contains(f.Severity));
        }

        if (kinds is { Count: > 0 })
        {
            findings = findings.Where(f => kinds.Contains(f.Kind));
        }

        if (!string.IsNullOrWhiteSpace(ruleId))
        {
            findings = findings.Where(f => f.RuleId == ruleId);
        }

        if (!string.IsNullOrWhiteSpace(pathPrefix))
        {
            findings = findings.Where(f => f.FilePath.StartsWith(pathPrefix));
        }

        return newOnly ? findings.Where(f => f.IsNew) : findings;
    }

    /// <summary>
    /// Leaves out findings whose issue, on their analysis's branch, is dismissed as false positive or won't fix: they
    /// do not count (ADR 0033).
    /// </summary>
    public static IQueryable<FindingRecord> NotDismissed(this IQueryable<FindingRecord> findings, LydiusDbContext db) =>
        findings
            .Join(db.Analyses, f => f.AnalysisId, a => a.Id, (f, a) => new { Finding = f, a.BranchId })
            .Where(x => !db.Issues.Any(i => i.BranchId == x.BranchId && i.Fingerprint == x.Finding.Fingerprint
                && (i.Status == IssueStatus.FalsePositive || i.Status == IssueStatus.WontFix)))
            .Select(x => x.Finding);

    /// <summary>New first, then most severe, then by path, rule and id (a stable order for paging).</summary>
    public static IOrderedQueryable<FindingRecord> NewAndSevereFirst(this IQueryable<FindingRecord> findings) =>
        // Severity is stored as text, so rank it explicitly.
        findings
            .OrderByDescending(f => f.IsNew)
            .ThenByDescending(f => f.Severity == Severity.Critical ? 4
                : f.Severity == Severity.High ? 3
                : f.Severity == Severity.Medium ? 2
                : f.Severity == Severity.Low ? 1 : 0)
            .ThenBy(f => f.FilePath).ThenBy(f => f.RuleId).ThenBy(f => f.Line).ThenBy(f => f.Id);

    public static (int Page, int PageSize) Paging(int? page, int? pageSize, int defaultSize, int maxSize) =>
        (Math.Max(1, page ?? 1), Math.Clamp(pageSize ?? defaultSize, 1, maxSize));
}
