using Lydius.Core.Findings;
using Lydius.Data.Entities;
using Lydius.Plugins;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Dashboard;

/// <summary>
/// Groups a filtered list of findings on the server, over the whole result and not one page (ADR 0058): the group
/// headers carry exact counts, and a group's own findings are fetched with <c>group=</c> when it is opened.
/// </summary>
internal static class FindingGrouping
{
    /// <summary>With <c>groupBy=auto</c>, lists up to this long stay flat.</summary>
    public const int AutoMinimum = 15;

    public const string None = "none";

    public static IReadOnlyList<string> Kinds { get; } = ["ruleGroup", "rule", "file", "severity"];

    /// <summary>
    /// How a list is grouped for <c>groupBy=</c>: that kind, or for <c>auto</c> rule groups when the list is long (or a
    /// group is opened) and flat otherwise; <see cref="None"/> when not asked for; null for an unknown kind.
    /// </summary>
    public static async Task<string?> ChooseAsync(IQueryable<FindingRecord> query, string? requested, bool groupOpened, CancellationToken ct)
    {
        if (requested is null)
        {
            return None;
        }

        if (requested != "auto")
        {
            return Kinds.Contains(requested, StringComparer.Ordinal) ? requested : null;
        }

        var isLong = groupOpened || await query.CountAsync(ct) > AutoMinimum;
        return isLong ? Kinds[0] : None;
    }

    /// <summary>One header per group, worst severity first, then the largest, then by name; "Other" goes last among rule groups.</summary>
    public static async Task<IReadOnlyList<FindingGroup>> SummariesAsync(
        IQueryable<FindingRecord> query, Guid analysisId, string by, IRuleRegistry rules, CancellationToken ct)
    {
        List<FindingGroup> groups;
        switch (by)
        {
            case "rule":
                groups = [.. (await query.GroupBy(f => f.RuleId)
                    .Select(g => new { g.Key, Count = g.Count(), Worst = g.Max(f => f.Severity), New = g.Count(f => f.IsNew && f.AnalysisId == analysisId) })
                    .ToListAsync(ct)).Select(g => new FindingGroup(g.Key, g.Key, g.Count, g.Worst, g.New))];
                break;
            case "file":
                groups = [.. (await query.GroupBy(f => f.FilePath)
                    .Select(g => new { g.Key, Count = g.Count(), Worst = g.Max(f => f.Severity), New = g.Count(f => f.IsNew && f.AnalysisId == analysisId) })
                    .ToListAsync(ct)).Select(g => new FindingGroup(g.Key, g.Key, g.Count, g.Worst, g.New))];
                break;
            case "severity":
                groups = [.. (await query.GroupBy(f => f.Severity)
                    .Select(g => new { g.Key, Count = g.Count(), New = g.Count(f => f.IsNew && f.AnalysisId == analysisId) })
                    .ToListAsync(ct)).Select(g => new FindingGroup(g.Key.ToString(), g.Key.ToString(), g.Count, g.Key, g.New))];
                break;
            default:
                var perRule = await query.GroupBy(f => new { f.RuleId, f.Kind })
                    .Select(g => new { g.Key.RuleId, g.Key.Kind, Count = g.Count(), Worst = g.Max(f => f.Severity), New = g.Count(f => f.IsNew && f.AnalysisId == analysisId) })
                    .ToListAsync(ct);
                groups = [.. perRule
                    .GroupBy(r => RuleGroups.Of(rules, r.Kind, r.RuleId), StringComparer.Ordinal)
                    .Select(g => new FindingGroup(g.Key, g.Key, g.Sum(r => r.Count), g.Max(r => r.Worst), g.Sum(r => r.New)))];
                break;
        }

        return [.. groups
            .OrderBy(g => by == "ruleGroup" && g.Key == RuleGroups.Other)
            .ThenByDescending(g => g.Worst)
            .ThenByDescending(g => g.Count)
            .ThenBy(g => g.Key, StringComparer.Ordinal)];
    }

    /// <summary>What places a finding in a grouped list.</summary>
    public sealed record Place(long Id, Guid AnalysisId, string RuleId, FindingKind Kind, string FilePath, Severity Severity);

    /// <summary>Sorted findings in the order a grouped list shows them: group by group, keeping their order within each.</summary>
    public static List<Place> InGroupOrder(IReadOnlyList<Place> sorted, IReadOnlyList<FindingGroup> groups, string by, IRuleRegistry rules)
    {
        var ranks = groups.Select((g, i) => (g.Key, Rank: i)).ToDictionary(g => g.Key, g => g.Rank, StringComparer.Ordinal);
        string KeyOf(Place f) => by switch
        {
            "rule" => f.RuleId,
            "file" => f.FilePath,
            "severity" => f.Severity.ToString(),
            _ => RuleGroups.Of(rules, f.Kind, f.RuleId),
        };
        return [.. sorted.OrderBy(f => ranks.GetValueOrDefault(KeyOf(f), int.MaxValue))];
    }

    /// <summary>The findings of one group.</summary>
    public static async Task<IQueryable<FindingRecord>> InGroupAsync(
        IQueryable<FindingRecord> query, string by, string key, IRuleRegistry rules, CancellationToken ct)
    {
        switch (by)
        {
            case "rule":
                return query.Where(f => f.RuleId == key);
            case "file":
                return query.Where(f => f.FilePath == key);
            case "severity":
                return Enum.TryParse<Severity>(key, ignoreCase: true, out var severity)
                    ? query.Where(f => f.Severity == severity)
                    : query.Where(_ => false);
            default:
                var pairs = await query.Select(f => new { f.RuleId, f.Kind }).Distinct().ToListAsync(ct);
                var ruleIds = pairs
                    .Where(p => string.Equals(RuleGroups.Of(rules, p.Kind, p.RuleId), key, StringComparison.Ordinal))
                    .Select(p => p.RuleId)
                    .ToList();
                return query.Where(f => ruleIds.Contains(f.RuleId));
        }
    }
}
