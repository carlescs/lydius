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
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Kind == "binary_expression")
        {
            return J.Op(node) is "==" or "!=" or "&&" or "||" && (IsLiteral(node.Field("left")) || IsLiteral(node.Field("right"))) && !CanBeNull(node) ? At(node, "Use the value itself, with a ! where needed.") : null;
        }

        if (node.Kind == "unary_expression")
        {
            return J.Op(node) == "!" && IsLiteral(node.Field("operand")) ? At(node, "Write the other literal.") : null;
        }

        return IsLiteral(node.Field("consequence")) && IsLiteral(node.Field("alternative")) ? At(node, "Use the condition itself.") : null;
    }

    private static bool IsCall(JavaNode? node) => node is not null && J.Name(node).StartsWith("is", StringComparison.Ordinal);

    private static bool IsLiteral(JavaNode? node) => node?.Kind is "true" or "false";

    /// <summary>Whether the comparison may be there for a <c>Boolean</c> that is null.</summary>
    private static bool CanBeNull(JavaNode node) =>
        J.IsBoxed(node.Field("left")) || J.TypeOf(node.Field("left")) is null && J.Op(node) is "==" or "!=" && !IsCall(node.Field("left"));
}
