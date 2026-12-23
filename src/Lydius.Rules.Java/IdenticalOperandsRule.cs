using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>a == a</c>, <c>a &amp;&amp; a</c>, <c>a - a</c> and <c>a.equals(a)</c>: one of the two was meant to be
/// something else.
/// </summary>
[LydiusRule(
    "java/identical-operands",
    FindingKind.Sast,
    "Same expression on both sides",
    Severity.Medium,
    "a == a, a && a, a - a and a.equals(a): one of the two was meant to be something else.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1764",
    Group = "Reliability")]
public sealed class IdenticalOperandsRule() : JavaNodeRule("binary_expression", "method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Kind == "binary_expression")
        {
            return J.Op(node) is not ("+" or "*" or "<<") && node.Field("left") is { } left && J.Same(left, node.Field("right")) && !J.IsLiteral(left) && J.IsPure(left) && !(J.Op(node) is "!=" or "==" && (J.Primitive(left) is "double" or "float" || J.TypeOf(left) is null)) ? At(node, "Both sides are the same. One of them is a mistake.") : null;
        }

        return J.Name(node) is "equals" or "compareTo" && J.Args(node) is [{ } only] && J.Same(J.Receiver(node), only) && J.IsPure(only) && !J.IsInTest(node) ? At(node, "This compares the value with itself.") : null;
    }
}
