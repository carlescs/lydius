using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>&lt;button role="button"&gt;</c> and <c>&lt;nav role="navigation"&gt;</c> in JSX.
/// </summary>
[LydiusRule(
    "typescript/redundant-role",
    FindingKind.Sast,
    "Role that the element already has",
    Severity.Info,
    "<button role=\"button\"> and <nav role=\"navigation\"> in JSX.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6822",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class RedundantRoleRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Jsx.IsHtml(node) && Jsx.Value(node, "role") is { } role && Aria.ImplicitRole(Jsx.Tag(node)) == role && Jsx.Tag(node) is not ("ul" or "ol" or "li") ? At(Jsx.Attribute(node, "role")!, $"A {Jsx.Tag(node)} already has this role. Remove it.") : null;
}
