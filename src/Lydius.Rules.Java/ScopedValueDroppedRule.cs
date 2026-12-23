using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// It gives back a carrier; without <c>run</c> or <c>call</c> nothing happens.
/// </summary>
[LydiusRule(
    "java/scoped-value-dropped",
    FindingKind.Sast,
    "ScopedValue.where without run or call",
    Severity.Medium,
    "It gives back a carrier; without run or call nothing happens.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-8432",
    Group = "Concurrency")]
public sealed class ScopedValueDroppedRule() : JavaNodeRule("expression_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Expression(node) is { Kind: "method_invocation" } call && J.Name(call) == "where" && J.Chain(call).Any(c => J.Receiver(c)?.Text == "ScopedValue") ? At(node, "Nothing happens yet. Add .run(…) or .call(…).") : null;
}
