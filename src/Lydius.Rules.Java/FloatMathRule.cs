using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Sums and products of <c>float</c> values that go into a <c>double</c>: the digits are already lost.
/// </summary>
[LydiusRule(
    "java/float-math",
    FindingKind.Sast,
    "Calculation with float",
    Severity.Low,
    "Sums and products of float values that go into a double: the digits are already lost.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2164",
    Group = "Reliability")]
public sealed class FloatMathRule() : JavaNodeRule("variable_declarator")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent is { Kind: "local_variable_declaration" or "field_declaration" } declaration && declaration.Field("type")?.Text == "double" && node.Field("value") is { } value && J.Inner(value) is { Kind: "binary_expression" } calculation && J.Primitive(calculation) == "float" ? At(calculation, "The result only has the digits of a float. Cast one of the numbers to double first.") : null;
}
