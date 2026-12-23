using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// CSS files without a rule.
/// </summary>
[LydiusRule(
    "css/empty-file",
    FindingKind.Sast,
    "Empty stylesheet",
    Severity.Info,
    "CSS files without a rule.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-4667",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class EmptyFileRule : ICssRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        return tree.LineOffset == 0 && tree.Root.NamedChildren.All(c => c.Kind == "comment") ? [new WebRuleMatch(tree.Root, "The file has no rules. Remove it.")] : [];
    }
}
