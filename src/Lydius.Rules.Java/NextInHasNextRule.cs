using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>hasNext()</c> methods that call <c>next()</c>: asking twice skips an element.
/// </summary>
[LydiusRule(
    "java/next-in-has-next",
    FindingKind.Sast,
    "hasNext that moves the iterator",
    Severity.Medium,
    "hasNext() methods that call next(): asking twice skips an element.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1849",
    Group = "Reliability")]
public sealed class NextInHasNextRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name")?.Text == "hasNext" && J.Parameters(node).Count == 0 && J.Own(node).FirstOrDefault(c => J.Name(c) == "next" && J.Args(c).Count == 0 && J.Receiver(c) is null or { Kind: "this" }) is { } call ? At(call, "Asking whether there is more must not move on. Keep the element in a field.") : null;
}
