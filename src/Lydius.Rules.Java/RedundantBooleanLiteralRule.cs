using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>a == true</c>, <c>a != false</c>, <c>!true</c> and <c>a ? true : false</c>.
/// </summary>
[LydiusRule(
    "java/redundant-boolean-literal",
    FindingKind.Sast,
    "Comparison with true or false",
    Severity.Info,
    "a == true, a != false, !true and a ? true : false.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1125",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantBooleanLiteralRule() : JavaNodeRule("binary_expression", "unary_expression", "ternary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Kind == "binary_expression" ? J.Op(node) is "==" or "!=" or "&&" or "||" && (node.Field("left")?.Kind is "true" or "false" || node.Field("right")?.Kind is "true" or "false") && !(J.IsBoxed(node.Field("left")) || J.TypeOf(node.Field("left")) is null && J.Op(node) is "==" or "!=" && !IsCall(node.Field("left"))) ? At(node, "Use the value itself, with a ! where needed.") : null
            : node.Kind == "unary_expression" ? J.Op(node) == "!" && node.Field("operand")?.Kind is "true" or "false" ? At(node, "Write the other literal.") : null
            : node.Field("consequence")?.Kind is "true" or "false" && node.Field("alternative")?.Kind is "true" or "false" ? At(node, "Use the condition itself.") : null;

    private static bool IsCall(JavaNode? node) => node is not null && J.Name(node).StartsWith("is", StringComparison.Ordinal);
}
