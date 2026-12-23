using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>assertThat(a).isNotNull(); assertThat(a).hasSize(1);</c>, where one chain says it.
/// </summary>
[LydiusRule(
    "java/assertions-to-chain",
    FindingKind.Sast,
    "Assertions on the same value in a row",
    Severity.Info,
    "assertThat(a).isNotNull(); assertThat(a).hasSize(1);, where one chain says it.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5853",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class AssertionsToChainRule() : JavaNodeRule("expression_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        Subject(node) is { } value && J.Sibling(node, -1) is { } before && Subject(before) == value && !(J.Sibling(before, -1) is { } first && Subject(first) == value) ? At(node, $"Go on with the assertion before it: assertThat({value}).….…") : null;

    private static string? Subject(JavaNode statement) => J.Expression(statement) is { Kind: "method_invocation" } call && J.AssertThat(call) is { } start && J.Args(start) is [{ } value] && J.IsPure(value) && !J.Chain(call).Any(c => J.Name(c) is "extracting" or "asInstanceOf" or "first" or "last" or "element" or "singleElement" or "map" or "asString" or "as" or "describedAs" or "size" or "filteredOn" or "returns") ? value.Text : null;
}
