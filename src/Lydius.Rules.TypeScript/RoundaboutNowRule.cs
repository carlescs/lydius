using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>new Date().getTime()</c> and <c>+new Date()</c>, where <c>Date.now()</c> says it.
/// </summary>
[LydiusRule(
    "typescript/roundabout-now",
    FindingKind.Sast,
    "Date made to read the time",
    Severity.Info,
    "new Date().getTime() and +new Date(), where Date.now() says it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7759",
    Group = "Modernization",
    IsCodeSmell = true)]
public sealed class RoundaboutNowRule() : TypeScriptNodeRule("new_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Callee(node) == "Date" && Ts.Args(node).Count == 0 && node.Parent is { } parent && (parent.Kind == "member_expression" && parent.Field("property")?.Text is "getTime" or "valueOf" && parent.Parent?.Kind == "call_expression" || parent.Kind == "unary_expression" && Ts.Op(parent) == "+" || parent.Parent is { Kind: "call_expression" } call && Ts.Callee(call) == "Number") ? At(node, "Use Date.now().") : null;
}
