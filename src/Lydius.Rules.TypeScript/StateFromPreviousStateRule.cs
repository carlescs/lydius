using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>this.setState({ n: this.state.n + 1 })</c>: React joins updates, and the old value may be out of date.
/// </summary>
[LydiusRule(
    "typescript/state-from-previous-state",
    FindingKind.Sast,
    "New state computed from this.state",
    Severity.Medium,
    "this.setState({ n: this.state.n + 1 }): React joins updates, and the old value may be out of date.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6756",
    Group = "React")]
public sealed class StateFromPreviousStateRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Callee(node) == "this.setState" && Ts.Args(node) is [{ Kind: "object" } state, ..] && state.Descendants("member_expression").Any(m => m.Text == "this.state") ? At(node, "The old value may be out of date here. Pass a function: (state) => ({ … }).") : null;
}
