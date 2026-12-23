using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>if (!a) {…} else {…}</c>: turn it around, and the reader needs one step less.
/// </summary>
[LydiusRule(
    "typescript/negated-condition",
    FindingKind.Sast,
    "Negated condition with an else",
    Severity.Info,
    "if (!a) {…} else {…}: turn it around, and the reader needs one step less.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7735",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class NegatedConditionRule() : TypeScriptNodeRule("if_statement", "ternary_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("alternative") is { } other && !(node.Kind == "if_statement" && other.NamedChildren.FirstOrDefault()?.Kind == "if_statement") && node.Parent?.Kind != "else_clause" && node.Field("condition") is { } condition && Ts.Inner(condition) is { } inner && (inner.Kind == "unary_expression" && Ts.Op(inner) == "!" || inner.Kind == "binary_expression" && Ts.Op(inner) is "!==" or "!=" && inner.Field("right") is { } right && !Ts.IsNullish(right)) ? At(condition, "Turn the condition and the branches around.") : null;
}
