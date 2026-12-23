using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>(String[]) list.toArray()</c> throws: the array is an <c>Object[]</c>.
/// </summary>
[LydiusRule(
    "java/untyped-to-array",
    FindingKind.Sast,
    "toArray without a type, cast to one",
    Severity.Medium,
    "(String[]) list.toArray() throws: the array is an Object[].",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3020",
    Group = "Reliability")]
public sealed class UntypedToArrayRule() : JavaNodeRule("cast_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("type")?.Kind == "array_type" && J.Simple(node.Field("type")) != "Object" && node.Field("value") is { } value && J.Name(value) == "toArray" && J.Args(value).Count == 0 && !(J.Receiver(value) is { } receiver && J.Chain(receiver).Any(c => J.Name(c) == "stream")) ? At(node, "The array is an Object[], so the cast throws. Pass new String[0].") : null;
}
