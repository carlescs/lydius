using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>assertEquals(actual, "expected")</c>: the message says it the wrong way round.
/// </summary>
[LydiusRule(
    "java/swapped-assertion-arguments",
    FindingKind.Sast,
    "Expected and actual value swapped",
    Severity.Low,
    "assertEquals(actual, \"expected\"): the message says it the wrong way round.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3415",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class SwappedAssertionArgumentsRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsAssertion(node, "assertEquals", "assertNotEquals", "assertSame", "assertArrayEquals") && node.Tree.Text.Contains("junit", StringComparison.Ordinal) && !node.Tree.Text.Contains("org.testng", StringComparison.Ordinal) && J.Args(node) is [{ } first, { } second] && !J.IsLiteral(first) && J.IsLiteral(second) && !Code.IsConstantName(first.Text) ? At(node, "The expected value comes first, or the failure message says it the wrong way round.") : null;
}
