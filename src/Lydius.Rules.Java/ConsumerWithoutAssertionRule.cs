using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>satisfies(a -&gt; a.isOpen())</c>: the result of the lambda is thrown away.
/// </summary>
[LydiusRule(
    "java/consumer-without-assertion",
    FindingKind.Sast,
    "AssertJ consumer that checks nothing",
    Severity.Medium,
    "satisfies(a -> a.isOpen()): the result of the lambda is thrown away.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6103",
    Group = "Tests")]
public sealed class ConsumerWithoutAssertionRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is "satisfies" or "allSatisfy" or "anySatisfy" or "noneSatisfy" or "hasOnlyOneElementSatisfying" or "satisfiesAnyOf" && J.AssertThat(node) is not null && J.Args(node).FirstOrDefault(a => a.Kind == "lambda_expression" && !a.Descendants("method_invocation").Any(c => J.Name(c) is var name && (name.StartsWith("assert", StringComparison.Ordinal) || name.StartsWith("verify", StringComparison.Ordinal) || name.StartsWith("check", StringComparison.Ordinal) || name.StartsWith("expect", StringComparison.Ordinal) || name == "then" || name == "fail"))) is { } lambda ? At(lambda, "Its result is thrown away. Call assertThat in it, or use matches.") : null;
}
