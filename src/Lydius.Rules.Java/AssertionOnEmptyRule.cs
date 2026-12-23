using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>assertThat(list).allMatch(…)</c> and <c>doesNotContain(…)</c> without a check that there is something in it.
/// </summary>
[LydiusRule(
    "java/assertion-on-empty",
    FindingKind.Sast,
    "Assertion that passes for an empty collection",
    Severity.Low,
    "assertThat(list).allMatch(…) and doesNotContain(…) without a check that there is something in it.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5841",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class AssertionOnEmptyRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is "allMatch" or "allSatisfy" or "noneMatch" or "noneSatisfy" or "doesNotContain" or "containsOnlyOnce" && J.AssertThat(node) is not null && J.Name(node) != "containsOnlyOnce" && node.Parent?.Kind == "expression_statement" && !J.Chain(node).Any(c => J.Name(c) is "isNotEmpty" or "isNotNull" or "contains" or "containsExactly" or "hasSizeGreaterThan" or "hasSize" or "containsAnyOf" or "isEqualTo" or "extracting" or "containsExactlyInAnyOrder") && J.IsCollection(J.Arg(J.AssertThat(node)!, 0)) ? At(node, "It also passes when the collection is empty. Add isNotEmpty() before it.") : null;
}
