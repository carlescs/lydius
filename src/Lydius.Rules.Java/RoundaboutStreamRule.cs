using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>filter(…).findFirst().isPresent()</c>, <c>filter(…).count() &gt; 0</c>, <c>!anyMatch(x -&gt; !…)</c>, <c>map(x
/// -&gt; x)</c> and <c>collect(counting())</c>.
/// </summary>
[LydiusRule(
    "java/roundabout-stream",
    FindingKind.Sast,
    "Stream with a shorter form",
    Severity.Low,
    "filter(…).findFirst().isPresent(), filter(…).count() > 0, !anyMatch(x -> !…), map(x -> x) and collect(counting()).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4034",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RoundaboutStreamRule() : JavaNodeRule("method_invocation", "binary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Kind == "binary_expression")
        {
            return J.Op(node) is ">" or "==" or "!=" && J.Integer(node.Field("right")) == 0 && node.Field("left") is { } left && J.Name(left) == "count" && J.Args(left).Count == 0 && J.Receiver(left) is { } filtered && J.Name(filtered) == "filter" ? At(node, "Use anyMatch or noneMatch, which stop at the first.") : null;
        }

        if (J.Name(node) is "isPresent" or "isEmpty" && J.Receiver(node) is { } found && J.Name(found) is "findFirst" or "findAny" && J.Receiver(found) is { } filter && J.Name(filter) == "filter")
        {
            return At(node, "Use anyMatch or noneMatch.");
        }

        return J.Name(node) == "collect" && J.Arg(node, 0) is { } collector && J.Name(collector) is "counting" or "maxBy" or "minBy" or "mapping" or "reducing" && J.Receiver(collector) is null or { Text: "Collectors" } ? At(node, $"Streams have this themselves: {(J.Name(collector) switch { "counting" => "count", "maxBy" => "max", "minBy" => "min", "mapping" => "map", _ => "reduce" })}.") : null;
    }
}
