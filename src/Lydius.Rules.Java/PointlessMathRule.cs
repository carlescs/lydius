using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Math.abs(3)</c>, <c>Math.ceil(intValue)</c>, <c>Math.round(intValue)</c> and <c>x % 1</c>.
/// </summary>
[LydiusRule(
    "java/pointless-math",
    FindingKind.Sast,
    "Calculation whose result is known",
    Severity.Low,
    "Math.abs(3), Math.ceil(intValue), Math.round(intValue) and x % 1.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2185",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class PointlessMathRule() : JavaNodeRule("method_invocation", "binary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Kind == "binary_expression")
        {
            return J.Op(node) == "%" && node.Field("right")?.Text == "1" && J.Primitive(node.Field("left")) is "int" or "long" ? At(node, "This is always 0.") : null;
        }

        return J.Receiver(node)?.Text == "Math" && J.Args(node) is [{ } only] && (J.Name(node) is "ceil" or "floor" or "round" or "rint" && J.Primitive(only) is "int" && !J.Inner(only).Text.Contains('/', StringComparison.Ordinal) || J.Name(node) == "abs" && J.IsNumber(only)) ? At(node, "The result is known: it is the number itself.") : null;
    }
}
