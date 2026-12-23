using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// JSX elements with a role such as <c>button</c> and a handler, which the keyboard cannot reach.
/// </summary>
[LydiusRule(
    "typescript/role-without-focus",
    FindingKind.Sast,
    "Interactive role without focus",
    Severity.Medium,
    "JSX elements with a role such as button and a handler, which the keyboard cannot reach.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6852",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class RoleWithoutFocusRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Jsx.IsHtml(node) && !Jsx.IsInteractive(node) && Jsx.Value(node, "role") is { } role && Aria.IsInteractiveRole(role) && Jsx.Handles(node, "onClick", "onKeyDown", "onKeyUp", "onMouseDown") && !Jsx.Has(node, "tabIndex") && Jsx.Attribute(node, "aria-disabled") is null ? At(node, "The keyboard cannot reach this. Add tabIndex={0}, or use a button.") : null;
}
