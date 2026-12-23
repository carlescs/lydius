using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>return (int) (a - b)</c> in a comparator: a difference below 1 becomes 0, so the values count as equal.
/// </summary>
[LydiusRule(
    "java/float-order-by-subtraction",
    FindingKind.Sast,
    "Decimals ordered by their difference",
    Severity.Medium,
    "return (int) (a - b) in a comparator: a difference below 1 becomes 0, so the values count as equal.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9148",
    Group = "Reliability")]
public sealed class FloatOrderBySubtractionRule() : JavaNodeRule("cast_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("type")?.Text == "int" && node.Field("value") is { } value && J.Inner(value) is { Kind: "binary_expression" } difference && J.Op(difference) == "-" && (J.Primitive(difference.Field("left")) is "double" or "float" || J.Primitive(difference.Field("right")) is "double" or "float") && (J.Method(node)?.Field("name")?.Text is "compareTo" or "compare" || node.Ancestors().FirstOrDefault(a => a.Kind == "lambda_expression") is { } lambda && J.Parameters(lambda).Count == 2) ? At(node, "A difference below 1 becomes 0. Use Double.compare.") : null;
}
