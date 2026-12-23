using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Elements with <c>aria-activedescendant</c> that cannot have the focus: nothing announces the active child.
/// </summary>
[LydiusRule(
    "typescript/aria-activedescendant-not-focusable",
    FindingKind.Sast,
    "aria-activedescendant on an element without focus",
    Severity.Low,
    "Elements with aria-activedescendant that cannot have the focus: nothing announces the active child.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6823",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class AriaActivedescendantNotFocusableRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Jsx.IsHtml(node) && Jsx.Attribute(node, "aria-activedescendant") is not null && !Jsx.IsInteractive(node) && !Jsx.Has(node, "tabIndex") ? At(node, "Only an element with the focus can use this. Add tabIndex={0}.") : null;
}
