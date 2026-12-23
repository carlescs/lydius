using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>JSON.parse(JSON.stringify(a))</c> turns dates into text and drops <c>undefined</c>, <c>Map</c> and <c>Set</c>.
/// <c>structuredClone</c> keeps them.
/// </summary>
[LydiusRule(
    "typescript/clone-through-json",
    FindingKind.Sast,
    "Copy made through JSON",
    Severity.Low,
    "JSON.parse(JSON.stringify(a)) turns dates into text and drops undefined, Map and Set. structuredClone keeps them.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7784",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class CloneThroughJsonRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Callee(node) == "JSON.parse" && Ts.Args(node) is [{ Kind: "call_expression" } inner] && Ts.Callee(inner) == "JSON.stringify" && Ts.Args(inner).Count == 1 ? At(node, "Dates become text, and Map and undefined get lost. Use structuredClone.") : null;
}
