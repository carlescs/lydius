using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>new Integer(3).toString()</c> and <c>"" + number</c>.
/// </summary>
[LydiusRule(
    "java/boxed-only-for-tostring",
    FindingKind.Sast,
    "Object made only to get a text",
    Severity.Info,
    "new Integer(3).toString() and \"\" + number.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1158",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class BoxedOnlyForTostringRule() : JavaNodeRule("method_invocation", "binary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Kind == "method_invocation")
        {
            return J.Name(node) == "toString" && J.Receiver(node) is { } receiver && (J.IsNew(receiver, "java.lang.Integer", "java.lang.Long", "java.lang.Double", "java.lang.Boolean") || J.Name(receiver) == "valueOf" && J.Receiver(receiver)?.Text is "Integer" or "Long" or "Double" or "Boolean") ? At(node, "Use the static toString, or String.valueOf.") : null;
        }

        return J.Op(node) == "+" && node.Field("left") is { Text: "\"\"" } && J.Outer(node)?.Kind != "binary_expression" && !J.IsString(node.Field("right")) ? At(node, "Use String.valueOf, which says what is meant.") : null;
    }
}
