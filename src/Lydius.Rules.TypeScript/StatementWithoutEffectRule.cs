using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Expression statements without an assignment, call or other effect.
/// </summary>
[LydiusRule(
    "typescript/statement-without-effect",
    FindingKind.Sast,
    "Statement that does nothing",
    Severity.Medium,
    "Expression statements without an assignment, call or other effect.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-905",
    Group = "Reliability")]
public sealed class StatementWithoutEffectRule() : TypeScriptNodeRule("expression_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.NamedChildren.FirstOrDefault(c => c.Kind != "comment") is { } expression && Ts.Inner(expression) is { Kind: "binary_expression" or "identifier" or "number" or "member_expression" or "array" or "object" or "true" or "false" or "null" or "arrow_function" or "unary_expression" or "regex" } inner
            && !(inner.Kind == "unary_expression" && Ts.Op(inner) is "void" or "delete" or "-" or "+" && Ts.Op(inner) is not ("-" or "+")) && !(inner.Kind == "unary_expression" && !Ts.IsPure(inner)) && !(inner.Kind == "binary_expression" && Ts.Op(inner) is "&&" or "||" or "??" && !Ts.IsPure(inner))
            && !(inner.Kind == "member_expression" && (Ts.IsInTest(node) || Ts.Expectation(inner) is not null || !Ts.IsPure(inner) || inner.Field("object")?.Text is "this" || inner.Text.EndsWith("offsetWidth", StringComparison.Ordinal) || inner.Text.EndsWith("offsetHeight", StringComparison.Ordinal)))
            && !(inner.Kind == "identifier" && Ts.Statements(node.Parent!).Count == 1) && !node.Tree.Root.Children.Any(c => c.IsError) && !expression.Descendants().Append(node).Any(d => d.IsError)
            ? At(node, "This computes a value and drops it. Assign it, call it, or remove it.")
            : null;
}
