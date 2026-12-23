using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>a.map(…).flat()</c>, where <c>flatMap</c> does both in one go.
/// </summary>
[LydiusRule(
    "typescript/map-then-flat",
    FindingKind.Sast,
    "map followed by flat",
    Severity.Info,
    "a.map(…).flat(), where flatMap does both in one go.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7752",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class MapThenFlatRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) == "flat" && (Ts.Args(node).Count == 0 || Ts.Args(node)[0].Text == "1") && Calls.Receiver(node) is { Kind: "call_expression" } map && Calls.CalleeName(map) == "map" && Ts.Args(map).Count == 1 ? At(node, "Use flatMap.") : null;
}
