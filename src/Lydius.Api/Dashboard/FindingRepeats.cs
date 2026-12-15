using System.Security.Cryptography;
using System.Text;
using Lydius.Api.Issues;
using Lydius.Core.Findings;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Dashboard;

/// <summary>
/// Marks the findings of a page that repeat one issue in several places (ADR 0072): the same rule, severity and
/// message as other findings of the whole list, which <see cref="FindingQueries.Sorted"/> keeps next to each other.
/// </summary>
internal static class FindingRepeats
{
    /// <param name="list">The whole filtered list the page is from (or the opened group), to count each repeat over.</param>
    /// <param name="page">
    /// The page's findings, each with its record's own new flag: the order keeps it, while the item shows whether
    /// the finding is new in the listed analysis (a finding of an older analysis never is, ADR 0045).
    /// </param>
    /// <param name="analysisId">The listed analysis, for the repeat's new count.</param>
    public static async Task<List<FindingItem>> MarkAsync(
        IQueryable<FindingRecord> list,
        IReadOnlyList<(FindingItem Item, bool RecordIsNew)> page,
        RepeatKey? by,
        Guid analysisId,
        CancellationToken ct)
    {
        if (by is not { } key || page.Count == 0)
        {
            return [.. page.Select(p => p.Item)];
        }

        // One query for the page: its rules and messages narrow the list, the exact match is made here.
        var ruleIds = page.Select(p => p.Item.RuleId).Distinct(StringComparer.Ordinal).ToList();
        var messages = page.Select(p => p.Item.Message).Distinct(StringComparer.Ordinal).ToList();
        var counts = await list
            .Where(f => ruleIds.Contains(f.RuleId) && messages.Contains(f.Message))
            .GroupBy(f => new { f.RuleId, f.Severity, f.Message, f.IsNew })
            .Select(g => new
            {
                g.Key.RuleId,
                g.Key.Severity,
                g.Key.Message,
                g.Key.IsNew,
                Count = g.Count(),
                New = g.Count(f => f.IsNew && f.AnalysisId == analysisId),
            })
            .ToListAsync(ct);
        var byKey = counts
            .GroupBy(c => KeyOf(key, c.RuleId, c.Severity, c.Message, c.IsNew), StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => (Count: g.Sum(c => c.Count), New: g.Sum(c => c.New)), StringComparer.Ordinal);

        return [.. page.Select(p =>
        {
            var repeatKey = KeyOf(key, p.Item.RuleId, p.Item.Severity, p.Item.Message, p.RecordIsNew);
            return byKey.TryGetValue(repeatKey, out var c) && c.Count > 1
                ? p.Item with { Repeat = new FindingRepeat(repeatKey, c.Count, c.New) }
                : p.Item;
        })];
    }

    /// <summary>A short key, the same on every page, that tells repeats apart without sending the message again.</summary>
    private static string KeyOf(RepeatKey key, string ruleId, Severity severity, string message, bool isNew)
    {
        var newness = (key, isNew) switch
        {
            (RepeatKey.NewnessRuleSeverityAndMessage, true) => "new",
            (RepeatKey.NewnessRuleSeverityAndMessage, false) => "old",
            _ => "",
        };
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{newness}\n{severity}\n{ruleId}\n{message}"));
        return Convert.ToHexStringLower(bytes)[..16];
    }
}
