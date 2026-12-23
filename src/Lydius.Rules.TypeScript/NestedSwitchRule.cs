using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>switch</c> statements inside another <c>switch</c>.
/// </summary>
[LydiusRule(
    "typescript/nested-switch",
    FindingKind.Sast,
    "Nested switch",
    Severity.Low,
    "switch statements inside another switch.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1821",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class NestedSwitchRule() : TypeScriptNodeRule("switch_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Ancestors().TakeWhile(a => !Calls.IsFunction(a)).Any(a => a.Kind == "switch_statement") ? At(node, "Move the inner switch to a function of its own.") : null;
}
