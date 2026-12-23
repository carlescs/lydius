using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// The <c>assert</c> keyword in tests: it does nothing without <c>-ea</c>.
/// </summary>
[LydiusRule(
    "java/assert-in-test",
    FindingKind.Sast,
    "assert in a test",
    Severity.Low,
    "The assert keyword in tests: it does nothing without -ea.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9427",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class AssertInTestRule() : JavaNodeRule("assert_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsInTest(node) ? At(node, "It does nothing without -ea. Use an assertion of the test library.") : null;
}
