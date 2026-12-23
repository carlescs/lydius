using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>aria-hidden</c> on JSX buttons, links with <c>href</c> and fields: the focus goes to something that is not
/// announced.
/// </summary>
[LydiusRule(
    "typescript/aria-hidden-focusable",
    FindingKind.Sast,
    "Focusable element hidden from screen readers",
    Severity.Medium,
    "aria-hidden on JSX buttons, links with href and fields: the focus goes to something that is not announced.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6825",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class AriaHiddenFocusableRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Jsx.IsHtml(node) && Jsx.Value(node, "aria-hidden") == "true" && Jsx.Value(node, "tabIndex") != "-1" && Jsx.Value(node, "type") != "hidden" && (Jsx.Tag(node) is "button" or "input" or "select" or "textarea" || Jsx.Tag(node) == "a" && Jsx.Attribute(node, "href") is not null || Jsx.Value(node, "tabIndex") == "0") && Jsx.Attribute(node, "disabled") is null ? At(node, "The focus goes to something that is not announced. Remove aria-hidden, or add tabIndex={-1}.") : null;
}
