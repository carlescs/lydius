using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>a != null &amp; a.b()</c>: the right side runs even when the left has decided.
/// </summary>
[LydiusRule(
    "java/non-short-circuit",
    FindingKind.Sast,
    "& or | between conditions",
    Severity.Medium,
    "a != null & a.b(): the right side runs even when the left has decided.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2178",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class NonShortCircuitRule() : JavaNodeRule("binary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Op(node) is ("&" or "|") and var op && (IsCondition(node.Field("left")!) || IsCondition(node.Field("right")!)) ? At(node, $"The right side always runs. Use {op}{op}.") : null;

    private static bool IsCondition(JavaNode node) => J.Inner(node) is { } inner && (J.Primitive(inner) == "boolean" || inner.Kind == "binary_expression" && J.Op(inner) is "==" or "!=" or "<" or ">" or "<=" or ">=" or "&&" or "||" || inner.Kind == "unary_expression" && J.Op(inner) == "!" || inner.Kind == "instanceof_expression");
}
