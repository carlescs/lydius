using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>assertThat(a).isTrue().as("…")</c> and <c>.usingComparator(…)</c> at the end: they apply to what follows, which
/// is nothing.
/// </summary>
[LydiusRule(
    "java/assertj-description-too-late",
    FindingKind.Sast,
    "AssertJ description after the assertion",
    Severity.Medium,
    "assertThat(a).isTrue().as(\"…\") and .usingComparator(…) at the end: they apply to what follows, which is nothing.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5833",
    Group = "Tests")]
public sealed class AssertjDescriptionTooLateRule() : JavaNodeRule("expression_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Expression(node) is { Kind: "method_invocation" } call && J.AssertThat(call) is not null && J.Name(call) is "as" or "describedAs" or "withFailMessage" or "overridingErrorMessage" or "usingComparator" or "usingRecursiveComparison" or "extracting" or "filteredOn" ? At(node, $"{J.Name(call)} only counts for the assertions after it. Move it before them.") : null;
}
