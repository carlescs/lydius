using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>assertTrue(a.equals(b))</c>, <c>assertTrue(a == null)</c> and <c>assertThat(a.size()).isEqualTo(3)</c>: the
/// failure does not show the values.
/// </summary>
[LydiusRule(
    "java/roundabout-assertion",
    FindingKind.Sast,
    "Assertion with a poor message",
    Severity.Low,
    "assertTrue(a.equals(b)), assertTrue(a == null) and assertThat(a.size()).isEqualTo(3): the failure does not show the values.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5785",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class RoundaboutAssertionRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.IsAssertion(node, "assertTrue", "assertFalse"))
        {
            return J.Args(node).FirstOrDefault(IsComparison) is not null && !(J.Method(node)?.Field("name")?.Text.Contains("equal", StringComparison.OrdinalIgnoreCase) ?? false)
                ? At(node, "A failure only says true or false. Use assertEquals, assertNull or assertSame.") : null;
        }

        return J.Receiver(node) is { } receiver && J.Name(receiver) == "assertThat" && J.Arg(receiver, 0) is { } subject && HidesValue(J.Name(node), subject)
            ? At(node, "A failure does not show the value. Use an assertion of AssertJ for it: hasSize, contains, isEmpty…") : null;
    }

    private static bool IsComparison(JavaNode value) => J.Name(value) == "equals" && J.Args(value).Count == 1 || value.Kind == "binary_expression" && J.Op(value) is "==" or "!=";

    private static bool HidesValue(string assertion, JavaNode subject) => assertion switch
    {
        "isEqualTo" => J.Name(subject) is "size" or "length" && J.Args(subject).Count == 0,
        "isTrue" or "isFalse" => J.Name(subject) is "equals" or "contains" or "isEmpty" or "startsWith" or "isPresent" || subject.Kind is "instanceof_expression" or "binary_expression" && J.Op(subject) is "==" or "!=" or null,
        _ => false,
    };
}
