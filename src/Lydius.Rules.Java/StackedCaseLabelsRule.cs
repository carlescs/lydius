using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>case 1: case 2:</c>, where <c>case 1, 2:</c> says it (Java 14).
/// </summary>
[LydiusRule(
    "java/stacked-case-labels",
    FindingKind.Sast,
    "Case labels one below the other",
    Severity.Info,
    "case 1: case 2:, where case 1, 2: says it (Java 14).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6208",
    Group = "Modernization",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class StackedCaseLabelsRule() : JavaNodeRule("switch_block_statement_group")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.NamedChildren.Where(c => !J.IsComment(c)).ToList() is [{ Kind: "switch_label" } label] && label.Text != "default" && J.Sibling(node, 1) is { Kind: "switch_block_statement_group" } next && next.NamedChildren.FirstOrDefault()?.Text != "default" && (J.Sibling(node, -1)?.NamedChildren.Count(c => !J.IsComment(c)) ?? 2) > 1 ? At(label, "Write the values after one case, with commas.") : null;
}
