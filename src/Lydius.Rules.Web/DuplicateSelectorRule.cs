using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Two rules with the same selectors in the same place.
/// </summary>
[LydiusRule(
    "css/duplicate-selector",
    FindingKind.Sast,
    "Rule written twice",
    Severity.Low,
    "Two rules with the same selectors in the same place.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-4666",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class DuplicateSelectorRule : ICssRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        if (!Css.IsPlain(tree))
        {
            yield break;
        }

        foreach (var container in tree.Nodes("stylesheet", "block"))
        {
            ct.ThrowIfCancellationRequested();
            var first = new Dictionary<string, WebNode>(StringComparer.Ordinal);
            foreach (var rule in container.NamedChildren.Where(c => c.Kind == "rule_set"))
            {
                var selector = Css.Selectors(rule);
                if (selector.Length > 0 && !first.TryAdd(selector, rule))
                {
                    yield return new WebRuleMatch(rule, $"{selector} is already on line {first[selector].StartLine}. Join them.");
                }
            }
        }
    }
}
