using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Labels in a <c>switch</c> that look like a case: <c>case</c> was forgotten.
/// </summary>
[LydiusRule(
    "typescript/label-in-switch",
    FindingKind.Sast,
    "Label in a switch",
    Severity.Medium,
    "Labels in a switch that look like a case: case was forgotten.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1219",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class LabelInSwitchRule() : TypeScriptNodeRule("labeled_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent?.Kind is "switch_case" or "switch_default" ? At(node, "This is a label, not a case. Write case before it.") : null;
}
