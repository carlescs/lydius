using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// switch statements in a case of another.
/// </summary>
[LydiusRule(
    "go/nested-switch",
    FindingKind.Sast,
    "switch inside a switch",
    Severity.Low,
    "switch statements in a case of another.",
    HelpUri = "https://go.dev/doc/effective_go#switch",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class NestedSwitchRule() : GoNodeRule("expression_switch_statement", "type_switch_statement")
{
    protected override GoRuleMatch? Check(GoNode node) =>
        node.Ancestors().TakeWhile(a => !G.IsFunction(a)).Any(a => a.Kind is "expression_switch_statement" or "type_switch_statement") ? At(node, "Move the inner switch to a function.") : null;
}
