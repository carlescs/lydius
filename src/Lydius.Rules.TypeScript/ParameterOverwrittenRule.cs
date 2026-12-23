using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Functions whose first statement gives a parameter a new value without reading it: what the caller passed is lost.
/// </summary>
[LydiusRule(
    "typescript/parameter-overwritten",
    FindingKind.Sast,
    "Parameter overwritten before it is read",
    Severity.Low,
    "Functions whose first statement gives a parameter a new value without reading it: what the caller passed is lost.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1226",
    Group = "Reliability")]
public sealed class ParameterOverwrittenRule() : TypeScriptNodeRule("assignment_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("left") is { Kind: "identifier" } name && node.Parent is { Kind: "expression_statement", Parent: { Kind: "statement_block", Parent: { } function } body } statement && Calls.IsFunction(function)
            && Ts.Statements(body)[0].Equals(statement) && Ts.Parameters(function).Exists(p => Ts.ParameterName(p) == name.Text)
            && node.Field("right") is { } value && !(value.Text == name.Text) && !value.Descendants().Any(d => d.Text == name.Text)
            ? At(node, $"The value passed as {name.Text} is never read. Use a variable of its own.")
            : null;
}
