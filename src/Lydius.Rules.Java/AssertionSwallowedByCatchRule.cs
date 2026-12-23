using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>assert…</c> in a <c>try</c> whose <c>catch</c> takes <c>AssertionError</c>, <c>Error</c> or <c>Throwable</c>:
/// it never fails.
/// </summary>
[LydiusRule(
    "java/assertion-swallowed-by-catch",
    FindingKind.Sast,
    "Assertion inside a try that catches it",
    Severity.Medium,
    "assert… in a try whose catch takes AssertionError, Error or Throwable: it never fails.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5779",
    Group = "Tests")]
public sealed class AssertionSwallowedByCatchRule() : JavaNodeRule("catch_clause")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Caught(node).Any(t => J.Simple(t) is "AssertionError" or "Error" or "Throwable") && node.Parent?.Field("body") is { } body && J.Own(body).FirstOrDefault(c => c.Kind == "method_invocation" && (J.Name(c).StartsWith("assert", StringComparison.Ordinal) || J.IsAssertion(c, "fail"))) is { } call && J.IsInTest(node) && !node.Descendants("throw_statement").Any() ? At(call, "The catch below takes the failure. Move the assertion out of the try.") : null;
}
