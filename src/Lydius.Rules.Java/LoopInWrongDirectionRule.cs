using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>for (int i = 0; i &lt; 10; i--)</c>: the loop runs until the number overflows.
/// </summary>
[LydiusRule(
    "java/loop-in-wrong-direction",
    FindingKind.Sast,
    "Loop counter that goes the wrong way",
    Severity.High,
    "for (int i = 0; i < 10; i--): the loop runs until the number overflows.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2251",
    Group = "Reliability")]
public sealed class LoopInWrongDirectionRule() : JavaNodeRule("for_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("condition") is { Kind: "binary_expression" } condition && node.Fields("update").FirstOrDefault() is { } step && Step(step) is { } move && condition.Field("left")?.Text == move.Name && (J.Op(condition) is "<" or "<=" && move.IsDown || J.Op(condition) is ">" or ">=" && !move.IsDown) ? At(step, "This moves away from the end of the loop.") : null;

    private static (string? Name, bool IsDown)? Step(JavaNode step) => step.Kind switch
    {
        "update_expression" => (step.NamedChildren.First().Text, step.Text.Contains("--", StringComparison.Ordinal)),
        "assignment_expression" when J.Op(step) is "+=" or "-=" && J.Integer(step.Field("right")) is > 0 => (step.Field("left")?.Text, J.Op(step) == "-="),
        _ => null,
    };
}
