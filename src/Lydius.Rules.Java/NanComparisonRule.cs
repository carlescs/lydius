using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>x == Double.NaN</c> is always false.
/// </summary>
[LydiusRule(
    "java/nan-comparison",
    FindingKind.Sast,
    "Comparison with NaN",
    Severity.High,
    "x == Double.NaN is always false.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9147",
    Group = "Reliability")]
public sealed class NanComparisonRule() : JavaNodeRule("binary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Op(node) is "==" or "!=" && (node.Field("left")?.Text is "Double.NaN" or "Float.NaN" || node.Field("right")?.Text is "Double.NaN" or "Float.NaN") ? At(node, "NaN is not equal to anything, itself included. Use Double.isNaN.") : null;
}
