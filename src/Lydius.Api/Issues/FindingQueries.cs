using Microsoft.EntityFrameworkCore;
using Lydius.Core.Findings;
using Lydius.Data;
using Lydius.Data.Entities;

namespace Lydius.Api.Issues;

/// <summary>What <see cref="FindingQueries.Matching"/> filters by.</summary>
/// <param name="PathPrefix">Start of the file path (relative to the scanned directory), e.g. <c>src/Api/</c>.</param>
internal sealed record FindingCriteria(
    IReadOnlyCollection<Severity>? Severities = null,
    IReadOnlyCollection<FindingKind>? Kinds = null,
    string? RuleId = null,
    string? PathPrefix = null,
    bool NewOnly = false,
    string? Search = null,
    bool? Hotspot = null,
    bool? CodeSmell = null);

/// <summary>Filters and order of an analysis's findings, shared by the dashboard and the project issue list.</summary>
internal static class FindingQueries
{
    /// <summary>Keeps the findings that match every filter given; null or empty filters keep everything.</summary>
    public static IQueryable<FindingRecord> Matching(this IQueryable<FindingRecord> findings, FindingCriteria criteria)
    {
        var (severities, kinds, ruleId, pathPrefix, newOnly, search, hotspot, codeSmell) = criteria;
        if (severities is { Count: > 0 })
        {
            findings = findings.Where(f => severities.Contains(f.Severity));
        }

        if (kinds is { Count: > 0 })
        {
            findings = findings.Where(f => kinds.Contains(f.Kind));
        }

        if (hotspot is { } isHotspot)
        {
            findings = findings.Where(f => f.IsSecurityHotspot == isHotspot);
        }

        if (codeSmell is { } isCodeSmell)
        {
            findings = findings.Where(f => f.IsCodeSmell == isCodeSmell);
        }

        if (!string.IsNullOrWhiteSpace(ruleId))
        {
            findings = findings.Where(f => f.RuleId == ruleId);
        }

        if (!string.IsNullOrWhiteSpace(pathPrefix))
        {
            findings = findings.Where(f => f.FilePath.StartsWith(pathPrefix));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = "%" + search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            findings = findings.Where(f =>
                EF.Functions.ILike(f.Message, pattern) || EF.Functions.ILike(f.FilePath, pattern) || EF.Functions.ILike(f.RuleId, pattern));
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
        findings
            .OrderByDescending(f => f.IsNew)
            .ThenByDescending(f => f.Severity)
            .ThenBy(f => f.FilePath).ThenBy(f => f.RuleId).ThenBy(f => f.Line).ThenBy(f => f.Id);

    /// <summary>
    /// The order a dashboard list was asked for: <c>location</c> (path, then line), <c>rule</c>, or by default new
    /// first, then most severe. Each ends on the id, so paging is stable. Except by location, findings with the same
    /// rule and message come next to each other (and for the default, the same newness), so the dashboard can show
    /// them as one issue in several places (<see cref="RepeatKey"/>, ADR 0072).
    /// </summary>
    public static IOrderedQueryable<FindingRecord> Sorted(this IQueryable<FindingRecord> findings, string? sort) =>
        sort switch
        {
            "location" => findings.OrderBy(f => f.FilePath).ThenBy(f => f.Line).ThenByDescending(f => f.Severity).ThenBy(f => f.RuleId).ThenBy(f => f.Id),
            "rule" => findings.OrderBy(f => f.RuleId).ThenByDescending(f => f.Severity).ThenBy(f => f.Message)
                .ThenBy(f => f.FilePath).ThenBy(f => f.Line).ThenBy(f => f.Id),
            _ => findings
                .OrderByDescending(f => f.IsNew)
                .ThenByDescending(f => f.Severity)
                .ThenBy(f => f.RuleId).ThenBy(f => f.Message)
                .ThenBy(f => f.FilePath).ThenBy(f => f.Line).ThenBy(f => f.Id),
        };

    /// <summary>
    /// What findings that <see cref="Sorted"/> puts next to each other share, for a sort that keeps repeats together;
    /// null for <c>location</c>, which does not.
    /// </summary>
    public static RepeatKey? RepeatKeyFor(string? sort) =>
        sort switch
        {
            "location" => null,
            "rule" => RepeatKey.RuleSeverityAndMessage,
            _ => RepeatKey.NewnessRuleSeverityAndMessage,
        };

    public static (int Page, int PageSize) Paging(int? page, int? pageSize, int defaultSize, int maxSize) =>
        (Math.Max(1, page ?? 1), Math.Clamp(pageSize ?? defaultSize, 1, maxSize));
}

/// <summary>What makes findings of a sorted list one repeated issue (<see cref="FindingQueries.RepeatKeyFor"/>).</summary>
internal enum RepeatKey
{
    RuleSeverityAndMessage,
    NewnessRuleSeverityAndMessage,
}
