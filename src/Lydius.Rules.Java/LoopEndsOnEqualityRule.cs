using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>for (…; i != 10; i += 3)</c>: it can step over the end.
/// </summary>
[LydiusRule(
    "java/loop-ends-on-equality",
    FindingKind.Sast,
    "Loop that ends on an exact number",
    Severity.Low,
    "for (…; i != 10; i += 3): it can step over the end.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-888",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class LoopEndsOnEqualityRule() : JavaNodeRule("for_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("condition") is { Kind: "binary_expression" } condition && J.Op(condition) == "!=" && condition.Field("left") is { Kind: "identifier" } counter && J.IsNumber(condition.Field("right")) && node.Fields("update").Any(u => u.Kind == "assignment_expression" && u.Field("left")?.Text == counter.Text && u.Field("right")?.Text != "1") ? At(condition, "A step can go past the end. Use < or >.") : null;
}
