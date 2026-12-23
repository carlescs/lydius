using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// JUnit assertions without a text for when they fail.
/// </summary>
[LydiusRule(
    "java/assertion-without-message",
    FindingKind.Sast,
    "Assertion without a message",
    Severity.Info,
    "JUnit assertions without a text for when they fail.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2698",
    Group = "Tests",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class AssertionWithoutMessageRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        (J.IsAssertion(node, "assertTrue", "assertFalse", "assertNull", "assertNotNull") && J.Args(node).Count == 1 || J.IsAssertion(node, "assertEquals", "assertNotEquals", "assertSame") && J.Args(node).Count == 2) && J.IsInTest(node) ? At(node, "Say in a message what it means when this fails.") : null;
}
