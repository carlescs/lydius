using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>setCount(count)</c>: nothing changes, and nothing renders.
/// </summary>
[LydiusRule(
    "typescript/state-set-to-itself",
    FindingKind.Sast,
    "State set to the value it has",
    Severity.Medium,
    "setCount(count): nothing changes, and nothing renders.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6443",
    Group = "React")]
public sealed class StateSetToItselfRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("function") is { Kind: "identifier" } setter && Ts.Args(node) is [{ Kind: "identifier" } value] && node.Ancestors().Where(Calls.IsFunction).Any(f => React.StateOf(f, setter.Text) == value.Text) && node.Tree.Nodes("variable_declarator").All(d => d.Field("name")?.Text != value.Text) && !node.Ancestors().Where(Calls.IsFunction).Any(f => Ts.Parameters(f).Exists(p => Ts.ParameterName(p) == value.Text)) ? At(node, "The state already has this value. Pass the new one.") : null;
}
