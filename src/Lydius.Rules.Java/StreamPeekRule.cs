using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>peek</c> in a stream: it may be skipped, as for <c>count()</c>.
/// </summary>
[LydiusRule(
    "java/stream-peek",
    FindingKind.Sast,
    "Stream.peek",
    Severity.Low,
    "peek in a stream: it may be skipped, as for count().",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3864",
    Group = "Reliability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class StreamPeekRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "peek" && J.Args(node) is [{ Kind: "lambda_expression" or "method_reference" }] && J.Chain(node).Any(c => J.Name(c) is "stream" or "of" or "map" or "filter") ? At(node, "The stream may skip it. Use map or forEach.") : null;
}
