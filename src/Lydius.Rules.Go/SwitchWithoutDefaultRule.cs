using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// switch statements that do not say what happens with other values.
/// </summary>
[LydiusRule(
    "go/switch-without-default",
    FindingKind.Sast,
    "switch without default",
    Severity.Low,
    "switch statements that do not say what happens with other values.",
    HelpUri = "https://go.dev/doc/effective_go#switch",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class SwitchWithoutDefaultRule() : GoNodeRule("expression_switch_statement", "type_switch_statement")
{
    protected override GoRuleMatch? Check(GoNode node) =>
        !node.NamedChildren.Any(c => c.Kind == "default_case") ? At(node, "Add a default, to say what happens with other values.") : null;
}
