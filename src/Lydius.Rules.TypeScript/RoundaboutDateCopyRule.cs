using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>new Date(date.getTime())</c>, where <c>new Date(date)</c> does the same.
/// </summary>
[LydiusRule(
    "typescript/roundabout-date-copy",
    FindingKind.Sast,
    "Date copied through its number",
    Severity.Info,
    "new Date(date.getTime()), where new Date(date) does the same.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7719",
    Group = "Modernization",
    IsCodeSmell = true)]
public sealed class RoundaboutDateCopyRule() : TypeScriptNodeRule("new_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Callee(node) == "Date" && Ts.Args(node) is [{ Kind: "call_expression" } inner] && Calls.CalleeName(inner) is "getTime" or "valueOf" && Ts.Args(inner).Count == 0 && Calls.Receiver(inner) is { } date ? At(node, $"Write new Date({date.Text}).") : null;
}
