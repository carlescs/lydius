using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Two <c>put</c> calls or assignments in a row with the same key.
/// </summary>
[LydiusRule(
    "java/map-value-replaced",
    FindingKind.Sast,
    "Map or array entry written twice",
    Severity.Medium,
    "Two put calls or assignments in a row with the same key.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4143",
    Group = "Reliability")]
public sealed class MapValueReplacedRule() : JavaNodeRule("expression_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (Key(J.Expression(node)) is { } key && Key(J.Expression(J.Sibling(node, -1))) == key && J.IsPure(J.Expression(node)!.Kind == "method_invocation" ? J.Args(J.Expression(node)!)[0] : J.Expression(node)!.Field("left")!))
        {
            return At(node, "The statement before writes the same place, and its value is lost.");
        }

        return null;
    }

    private static string? Key(JavaNode? expression)
    {
        if (expression is { Kind: "method_invocation" } && J.Name(expression) == "put" && J.Args(expression) is [{ } key, _] && J.Receiver(expression) is { } map && J.IsMap(map))
        {
            return $"{map.Text}[{key.Text}]";
        }

        return expression is { Kind: "assignment_expression" } && J.Op(expression) == "=" && expression.Field("left") is { Kind: "array_access" } element && !expression.Field("right")!.Text.Contains(element.Field("array")!.Text, StringComparison.Ordinal) ? element.Text : null;
    }
}
