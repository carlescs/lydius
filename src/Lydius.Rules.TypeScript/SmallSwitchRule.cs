using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>switch</c> statements with fewer than three cases: an <c>if</c> is shorter.
/// </summary>
[LydiusRule(
    "typescript/small-switch",
    FindingKind.Sast,
    "switch with one or two cases",
    Severity.Info,
    "switch statements with fewer than three cases: an if is shorter.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1301",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class SmallSwitchRule() : TypeScriptNodeRule("switch_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("body")?.NamedChildren.Count(c => c.Kind is "switch_case" or "switch_default") is < 3 ? At(node, "An if says this in fewer lines.") : null;
}
