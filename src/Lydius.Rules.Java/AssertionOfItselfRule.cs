using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>assertEquals(a, a)</c> and <c>assertThat(a).isEqualTo(a)</c>.
/// </summary>
[LydiusRule(
    "java/assertion-of-itself",
    FindingKind.Sast,
    "Assertion that compares a value with itself",
    Severity.Medium,
    "assertEquals(a, a) and assertThat(a).isEqualTo(a).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5863",
    Group = "Tests")]
public sealed class AssertionOfItselfRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if ((J.IsAssertion(node, "assertEquals", "assertSame", "assertArrayEquals", "assertNotEquals") && J.Args(node) is [{ } first, { } second] ? J.Same(first, second) && J.IsPure(first) : J.Name(node) is "isEqualTo" or "isSameAs" or "isNotEqualTo" && J.Receiver(node) is { } receiver && J.Name(receiver) == "assertThat" && J.Same(J.Arg(receiver, 0), J.Arg(node, 0)) && J.IsPure(J.Arg(node, 0)!)) && !(J.Method(node)?.Field("name")?.Text.Contains("equal", StringComparison.OrdinalIgnoreCase) ?? false) && !(J.Method(node)?.Field("name")?.Text.Contains("hash", StringComparison.OrdinalIgnoreCase) ?? false))
        {
            return At(node, "Both values are the same, so this always passes. One of them is a mistake.");
        }

        return null;
    }
}
