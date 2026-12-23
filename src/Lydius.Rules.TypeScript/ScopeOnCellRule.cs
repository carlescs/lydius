using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// JSX <c>scope</c> attributes on <c>&lt;td&gt;</c> and others.
/// </summary>
[LydiusRule(
    "typescript/scope-on-cell",
    FindingKind.Sast,
    "scope on an element other than th",
    Severity.Info,
    "JSX scope attributes on <td> and others.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-9380",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class ScopeOnCellRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Jsx.IsHtml(node) && Jsx.Tag(node) != "th" && Jsx.Attribute(node, "scope") is { } scope ? At(scope, "Only th has a scope. Use th, or remove it.") : null;
}
