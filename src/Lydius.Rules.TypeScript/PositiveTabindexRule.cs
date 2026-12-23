using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// JSX <c>tabIndex</c> of one or more, which takes the element out of the page's order.
/// </summary>
[LydiusRule(
    "typescript/positive-tabindex",
    FindingKind.Sast,
    "tabIndex above 0",
    Severity.Low,
    "JSX tabIndex of one or more, which takes the element out of the page's order.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6841",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class PositiveTabindexRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Jsx.Value(node, "tabIndex") is { } value && int.TryParse(value, out var index) && index > 0 ? At(Jsx.Attribute(node, "tabIndex")!, "The focus jumps here before the rest of the page. Use 0 or -1.") : null;
}
