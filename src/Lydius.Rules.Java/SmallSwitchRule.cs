using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>switch</c> with one or two cases, which <c>if</c> says more simply.
/// </summary>
[LydiusRule(
    "java/small-switch",
    FindingKind.Sast,
    "switch with few cases",
    Severity.Info,
    "switch with one or two cases, which if says more simply.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1301",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class SmallSwitchRule() : JavaNodeRule("switch_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("body")?.NamedChildren.Where(c => !J.IsComment(c)).ToList() is { Count: < 3 } groups && groups.TrueForAll(g => g.Kind == "switch_block_statement_group") && node.Parent?.Kind is "block" or "switch_block_statement_group" ? At(node, "An if says this more simply.") : null;
}
