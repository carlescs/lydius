using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// A <c>useState</c> setter called directly in the body of the component: it renders again without end.
/// </summary>
[LydiusRule(
    "typescript/state-set-while-rendering",
    FindingKind.Sast,
    "State set while rendering",
    Severity.High,
    "A useState setter called directly in the body of the component: it renders again without end.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6442",
    Group = "React")]
public sealed class StateSetWhileRenderingRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent is { Kind: "expression_statement", Parent: { Kind: "statement_block", Parent: { } function } } && Calls.IsFunction(function) && node.Field("function") is { Kind: "identifier" } setter && React.StateOf(function, setter.Text) is not null ? At(node, "Every render sets the state, which renders again. Do it in an event or useEffect.") : null;
}
