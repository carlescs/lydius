using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>list.size() &gt;= 0</c> is always true and <c>array.length &lt; 0</c> never.
/// </summary>
[LydiusRule(
    "java/pointless-size-check",
    FindingKind.Sast,
    "Size compared with less than zero",
    Severity.Medium,
    "list.size() >= 0 is always true and array.length < 0 never.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3981",
    Group = "Reliability")]
public sealed class PointlessSizeCheckRule() : JavaNodeRule("binary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Op(node) is ">=" or "<" && J.Integer(node.Field("right")) == 0 && node.Field("left") is { } left && (J.Name(left) is "size" or "length" && J.Args(left).Count == 0 || left.Kind == "field_access" && left.Field("field")?.Text == "length"))
        {
            return At(node, $"This is always {(J.Op(node) == ">=" ? "true" : "false")}. Use > 0 or isEmpty().");
        }

        return null;
    }
}
