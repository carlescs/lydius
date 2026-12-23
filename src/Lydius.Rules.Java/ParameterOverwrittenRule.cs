using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Methods whose first statement gives a parameter a new value without reading it.
/// </summary>
[LydiusRule(
    "java/parameter-overwritten",
    FindingKind.Sast,
    "Parameter overwritten before it is read",
    Severity.Low,
    "Methods whose first statement gives a parameter a new value without reading it.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1226",
    Group = "Reliability")]
public sealed class ParameterOverwrittenRule() : JavaNodeRule("assignment_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Op(node) == "=" && node.Field("left") is { Kind: "identifier" } name && node.Parent is { Kind: "expression_statement", Parent: { Kind: "block" or "constructor_body", Parent: { Kind: "method_declaration" or "constructor_declaration" } method } body } statement && J.Statements(body)[0].Equals(statement) && J.Parameters(method).Exists(p => J.ParameterName(p) == name.Text) && !node.Field("right")!.Descendants().Append(node.Field("right")!).Any(d => d.Text == name.Text)
            ? At(node, $"What the caller passed as {name.Text} is lost. Use a variable, or remove the parameter.") : null;
}
