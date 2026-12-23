using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>switch</c> statements without a <c>default</c>: a new value is ignored in silence.
/// </summary>
[LydiusRule(
    "typescript/switch-without-default",
    FindingKind.Sast,
    "switch without default",
    Severity.Low,
    "switch statements without a default: a new value is ignored in silence.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-131",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class SwitchWithoutDefaultRule() : TypeScriptNodeRule("switch_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("body")?.NamedChildren.Any(c => c.Kind == "switch_default") == false ? At(node, "Values without a case are ignored in silence. Add a default that handles or rejects them.") : null;
}
