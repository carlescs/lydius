using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>[].concat(...a)</c> and <c>a.reduce((b, c) =&gt; b.concat(c), [])</c>, where <c>a.flat()</c> says it.
/// </summary>
[LydiusRule(
    "typescript/roundabout-flat",
    FindingKind.Sast,
    "Array flattened by hand",
    Severity.Info,
    "[].concat(...a) and a.reduce((b, c) => b.concat(c), []), where a.flat() says it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7751",
    Group = "Modernization",
    IsCodeSmell = true)]
public sealed class RoundaboutFlatRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Callee(node) == "[].concat" && Ts.Args(node) is [{ Kind: "spread_element" }] || Ts.Callee(node) is "[].concat.apply" or "Array.prototype.concat.apply"
            || Calls.CalleeName(node) == "reduce" && Ts.Args(node) is [{ Kind: "arrow_function" } function, { Kind: "array", Text: "[]" }] && Ts.Parameters(function) is [var first, var second] && function.Field("body")?.Text is { } body && (body == $"{Ts.ParameterName(first)}.concat({Ts.ParameterName(second)})" || body == $"[...{Ts.ParameterName(first)}, ...{Ts.ParameterName(second)}]") ? At(node, "Use flat().") : null;
}
