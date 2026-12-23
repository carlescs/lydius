using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>map.computeIfAbsent(key, k -&gt; null)</c>: nothing is stored.
/// </summary>
[LydiusRule(
    "java/computeifabsent-null",
    FindingKind.Sast,
    "computeIfAbsent that gives null",
    Severity.Medium,
    "map.computeIfAbsent(key, k -> null): nothing is stored.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6104",
    Group = "Reliability")]
public sealed class ComputeifabsentNullRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is "computeIfAbsent" or "computeIfPresent" && J.Args(node) is [_, { Kind: "lambda_expression" } function] && J.IsNull(function.Field("body")) ? At(function, "null is never stored. Use put, or remove.") : null;
}
