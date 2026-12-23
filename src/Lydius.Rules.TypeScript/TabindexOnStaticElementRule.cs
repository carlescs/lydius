using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>tabIndex={0}</c> on JSX elements without a role or handler.
/// </summary>
[LydiusRule(
    "typescript/tabindex-on-static-element",
    FindingKind.Sast,
    "Focus on an element that does nothing",
    Severity.Low,
    "tabIndex={0} on JSX elements without a role or handler.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6845",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class TabindexOnStaticElementRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Jsx.IsHtml(node) && Jsx.Value(node, "tabIndex") == "0" && !Jsx.IsInteractive(node) && Jsx.Tag(node) != "a" && !Jsx.Has(node, "role") && !node.Fields("attribute").Any(a => a.NamedChildren.FirstOrDefault()?.Text is ['o', 'n', >= 'A' and <= 'Z', ..] or "aria-label" or "contentEditable" or "aria-labelledby") ? At(node, "Keyboard users stop here for nothing. Remove tabIndex, or add a role.") : null;
}
