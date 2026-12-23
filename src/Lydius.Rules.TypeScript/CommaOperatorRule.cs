using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>a, b</c> as an expression, other than in the head of a <c>for</c>.
/// </summary>
[LydiusRule(
    "typescript/comma-operator",
    FindingKind.Sast,
    "Comma operator",
    Severity.Low,
    "a, b as an expression, other than in the head of a for.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-878",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class CommaOperatorRule() : TypeScriptNodeRule("sequence_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent?.Kind is not ("sequence_expression" or "for_statement") && !(node.Parent is { Kind: "parenthesized_expression" } && node.NamedChildren.First() is { Kind: "number", Text: "0" }) && node.Parent?.Parent?.Kind != "switch_case" && node.Parent?.Kind != "switch_case" ? At(node, "Only the last value counts, and the comma is easy to miss. Write two statements.") : null;
}
