using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Test methods that call nothing named like an assertion, verification or expectation.
/// </summary>
[LydiusRule(
    "java/test-without-assertion",
    FindingKind.Sast,
    "Test without an assertion",
    Severity.Low,
    "Test methods that call nothing named like an assertion, verification or expectation.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2699",
    Group = "Tests",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class TestWithoutAssertionRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsTest(node) && J.Annotation(node, "Test") is var annotation && J.Element(annotation, "expected") is null && node.Field("body") is { } body && !body.Descendants("method_invocation").Any(c => Names.Any(n => J.Name(c).Contains(n, StringComparison.OrdinalIgnoreCase))) ? At(node.Field("name")!, "This test passes as long as nothing throws. Assert what should happen.") : null;

    private static readonly string[] Names = ["assert", "verify", "expect", "fail", "should", "check", "ensure", "andReturn", "validate", "matches", "then"];
}
