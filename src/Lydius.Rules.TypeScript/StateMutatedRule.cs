using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>this.state.x = …</c> outside of the constructor: React does not render again.
/// </summary>
[LydiusRule(
    "typescript/state-mutated",
    FindingKind.Sast,
    "State changed directly",
    Severity.High,
    "this.state.x = … outside of the constructor: React does not render again.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6746",
    Group = "React",
    IsCodeSmell = true)]
public sealed class StateMutatedRule() : TypeScriptNodeRule("assignment_expression", "augmented_assignment_expression", "update_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        (node.Field("left") ?? node.Field("argument")) is { Kind: "member_expression" or "subscript_expression" } target && target.Text.StartsWith("this.state", StringComparison.Ordinal) && Calls.EnclosingFunction(node) is var function && function?.Field("name")?.Text != "constructor" && node.Tree.Imports.Values.Any(i => i.Module == "react") ? At(node, "React does not notice this. Call setState.") : null;
}
