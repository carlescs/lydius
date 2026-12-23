using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Lambdas of <c>assertThrows</c> with more than one statement: any of them may throw.
/// </summary>
[LydiusRule(
    "java/several-calls-in-assert-throws",
    FindingKind.Sast,
    "assertThrows with several calls",
    Severity.Low,
    "Lambdas of assertThrows with more than one statement: any of them may throw.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5778",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class SeveralCallsInAssertThrowsRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsAssertion(node, "assertThrows", "assertThrowsExactly") && J.Args(node).FirstOrDefault(a => a.Kind == "lambda_expression") is { } body && body.Field("body") is { Kind: "block" } block && J.Statements(block).Count(s => s.Descendants().Any(n => n.Kind is "method_invocation" or "object_creation_expression")) > 1 ? At(body, "Any of these may throw. Keep only the call you test, and do the rest before.") : null;
}
