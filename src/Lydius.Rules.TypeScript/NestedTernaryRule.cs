using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>a ? b : c ? d : e</c>, other than in JSX.
/// </summary>
[LydiusRule(
    "typescript/nested-ternary",
    FindingKind.Sast,
    "Nested conditional expression",
    Severity.Low,
    "a ? b : c ? d : e, other than in JSX.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3358",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class NestedTernaryRule() : TypeScriptNodeRule("ternary_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent is { } parent && (parent.Kind == "ternary_expression" || parent.Kind == "parenthesized_expression" && parent.Parent?.Kind == "ternary_expression") && !(parent.Parent?.Parent?.Kind == "ternary_expression" && parent.Kind == "parenthesized_expression" && parent.Parent.Parent.Kind == "ternary_expression")
            && !node.Ancestors().TakeWhile(a => a.Kind is "ternary_expression" or "parenthesized_expression" or "jsx_expression").Any(a => a.Kind == "jsx_expression") && !node.Descendants().Any(d => d.Kind is "jsx_element" or "jsx_self_closing_element") ? At(node, "Use if statements, or a function that returns early.") : null;
}
