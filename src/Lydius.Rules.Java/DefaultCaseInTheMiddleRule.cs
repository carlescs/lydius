using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// A <c>default</c> that is neither first nor last.
/// </summary>
[LydiusRule(
    "java/default-case-in-the-middle",
    FindingKind.Sast,
    "default among the cases",
    Severity.Low,
    "A default that is neither first nor last.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4524",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class DefaultCaseInTheMiddleRule() : JavaNodeRule("switch_block_statement_group", "switch_rule")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.NamedChildren.FirstOrDefault(c => c.Kind == "switch_label") is { } label && label.Text.TrimEnd(':', ' ') == "default" && J.Sibling(node, 1) is not null && J.Sibling(node, -1) is not null ? At(label, "Readers look for it at the end.") : null;
}
