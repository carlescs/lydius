using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>==</c> and <c>!=</c> between a <c>double</c> or <c>float</c> and a fraction or another calculation: <c>0.1 +
/// 0.2 == 0.3</c> is false.
/// </summary>
[LydiusRule(
    "java/float-equality",
    FindingKind.Sast,
    "Decimal numbers compared with ==",
    Severity.Low,
    "== and != between a double or float and a fraction or another calculation: 0.1 + 0.2 == 0.3 is false.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1244",
    Group = "Reliability")]
public sealed class FloatEqualityRule() : JavaNodeRule("binary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Op(node) is "==" or "!=" && node.Field("left") is { } left && node.Field("right") is { } right && J.Primitive(left) is { } first && J.Primitive(right) is { } second && (first is "double" or "float" || second is "double" or "float") && !J.Same(left, right) && (IsFraction(left) || IsFraction(right) || J.Inner(left).Kind == "binary_expression" || J.Inner(right).Kind == "binary_expression")
            ? At(node, "Rounding makes this false for values that look equal. Compare the difference with a small number.") : null;

    /// <summary>Whole numbers have an exact value.</summary>
    private static bool IsFraction(JavaNode node) => J.Inner(node) is { Kind: "decimal_floating_point_literal" } number && number.Text.TrimEnd('f', 'F', 'd', 'D').TrimEnd('0').Split('.') is [_, { Length: > 0 }];
}
