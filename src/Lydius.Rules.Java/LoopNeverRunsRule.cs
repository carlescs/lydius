using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>for</c> loops whose condition is false for the first value.
/// </summary>
[LydiusRule(
    "java/loop-never-runs",
    FindingKind.Sast,
    "Loop that never starts",
    Severity.Medium,
    "for loops whose condition is false for the first value.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2252",
    Group = "Reliability")]
public sealed class LoopNeverRunsRule() : JavaNodeRule("for_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("init") is { Kind: "local_variable_declaration" } init && init.Fields("declarator").ToList() is [{ } counter] && J.Integer(counter.Field("value")) is { } first && node.Field("condition") is { Kind: "binary_expression" } condition && condition.Field("left")?.Text == counter.Field("name")?.Text && J.Integer(condition.Field("right")) is { } last
            && J.Op(condition) switch { "<" => first >= last, "<=" => first > last, ">" => first <= last, ">=" => first < last, "==" => first != last, _ => false } ? At(condition, "This is false for the first value, so the loop never runs.") : null;
}
