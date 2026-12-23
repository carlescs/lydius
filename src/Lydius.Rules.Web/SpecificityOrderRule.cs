using System.Text.RegularExpressions;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>.a b { color }</c> followed by <c>b { color }</c> for the same property: the later rule does not win where both
/// match.
/// </summary>
[LydiusRule(
    "css/specificity-order",
    FindingKind.Sast,
    "Weaker selector after a stronger one",
    Severity.Low,
    ".a b { color } followed by b { color } for the same property: the later rule does not win where both match.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-4664",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed partial class SpecificityOrderRule : ICssRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var container in tree.Nodes("stylesheet", "block"))
        {
            ct.ThrowIfCancellationRequested();
            var rules = container.NamedChildren.Where(c => c.Kind == "rule_set")
                .Select(r => (Node: r, Selector: Css.Selectors(r)))
                .Where(r => r.Selector.Length > 0 && IsSimple(r.Selector))
                .Select(r => new Rule(r.Node, r.Selector, Weight(r.Selector), Css.Declarations(r.Node).Select(Css.Property).ToHashSet(StringComparer.Ordinal)))
                .GroupBy(r => Last(r.Selector), StringComparer.Ordinal);
            foreach (var same in rules.Select(g => g.ToList()))
            {
                for (var i = 1; i < same.Count; i++)
                {
                    if (same.Take(i).FirstOrDefault(r => r.Weight.CompareTo(same[i].Weight) > 0 && r.Properties.Overlaps(same[i].Properties)) is { } stronger)
                    {
                        yield return new WebRuleMatch(same[i].Node, $"{stronger.Selector} on line {stronger.Node.StartLine} wins where both match. Put it after this rule.");
                    }
                }
            }
        }
    }

    private sealed record Rule(WebNode Node, string Selector, (int Ids, int Classes, int Elements) Weight, HashSet<string> Properties);

    private static bool IsSimple(string selector) => !selector.Contains(',', StringComparison.Ordinal) && !selector.Contains('(', StringComparison.Ordinal) && !selector.Contains('&', StringComparison.Ordinal);

    private static string Last(string selector) => selector[(selector.LastIndexOfAny([' ', '>', '+', '~']) + 1)..];

    private static (int Ids, int Classes, int Elements) Weight(string selector) => (Id().Count(selector), Class().Count(selector), Element().Count(selector));

    [GeneratedRegex(@"#[\w-]+", RegexOptions.CultureInvariant)]
    private static partial Regex Id();

    [GeneratedRegex(@"\.[\w-]+|\[[^\]]*\]|(?<!:):(?!:)[\w-]+", RegexOptions.CultureInvariant)]
    private static partial Regex Class();

    [GeneratedRegex(@"(?:^|[\s>+~])[a-zA-Z][\w-]*|::[\w-]+", RegexOptions.CultureInvariant)]
    private static partial Regex Element();
}
