using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>f.apply(null, list)</c>, which is <c>f(...list)</c>.
/// </summary>
[LydiusRule(
    "typescript/spread-instead-of-apply",
    FindingKind.Sast,
    "apply to pass an array",
    Severity.Info,
    "f.apply(null, list), which is f(...list).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6666",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class SpreadInsteadOfApplyRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) == "apply" && Ts.Args(node) is [var self, var list] && list.Kind != "array" && list.Text != "arguments" && (Ts.IsNullish(self) || Calls.Receiver(node) is { Kind: "member_expression" } method && Ts.Same(method.Field("object"), self)) ? At(node, "Write f(...list).") : null;
}
