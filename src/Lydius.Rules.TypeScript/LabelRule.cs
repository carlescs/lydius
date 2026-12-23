using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Labels on statements that are not loops or blocks, and on loops: jumps to them are hard to follow.
/// </summary>
[LydiusRule(
    "typescript/label",
    FindingKind.Sast,
    "Label",
    Severity.Low,
    "Labels on statements that are not loops or blocks, and on loops: jumps to them are hard to follow.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1119",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class LabelRule() : TypeScriptNodeRule("labeled_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        At(node, "Move the inner loop to a function and use return.");
}
