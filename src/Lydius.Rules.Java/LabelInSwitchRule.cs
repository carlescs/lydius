using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>foo:</c> in a <c>switch</c>, where <c>case FOO:</c> was meant.
/// </summary>
[LydiusRule(
    "java/label-in-switch",
    FindingKind.Sast,
    "Label among the cases",
    Severity.Medium,
    "foo: in a switch, where case FOO: was meant.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1219",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class LabelInSwitchRule() : JavaNodeRule("labeled_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent?.Kind == "switch_block_statement_group" && !node.Descendants().Any(n => n.Kind is "break_statement" or "continue_statement" && n.NamedChildren.Any()) ? At(node, "This is a label, not a case. The word case may be missing.") : null;
}
