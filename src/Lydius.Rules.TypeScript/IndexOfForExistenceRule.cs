using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>a.indexOf(b) !== -1</c>, where <c>a.includes(b)</c> says it.
/// </summary>
[LydiusRule(
    "typescript/index-of-for-existence",
    FindingKind.Sast,
    "indexOf to see whether it is there",
    Severity.Info,
    "a.indexOf(b) !== -1, where a.includes(b) says it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7765",
    Group = "Modernization",
    IsCodeSmell = true)]
public sealed class IndexOfForExistenceRule() : TypeScriptNodeRule("binary_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("left") is { Kind: "call_expression" } call && Calls.CalleeName(call) is "indexOf" or "lastIndexOf" && Ts.Args(call).Count == 1 && (node.Field("right")?.Text == "-1" && Ts.Op(node) is "===" or "!==" or "==" or "!=" or ">" || node.Field("right")?.Text == "0" && Ts.Op(node) is ">=" or "<") ? At(node, "Use includes.") : null;
}
