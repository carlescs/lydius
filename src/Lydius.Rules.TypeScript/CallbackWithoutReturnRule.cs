using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Callbacks of <c>map</c>, <c>filter</c>, <c>find</c>, <c>some</c>, <c>every</c>, <c>reduce</c>, <c>sort</c> and
/// <c>flatMap</c> with a body that never returns a value.
/// </summary>
[LydiusRule(
    "typescript/callback-without-return",
    FindingKind.Sast,
    "Array callback that returns nothing",
    Severity.High,
    "Callbacks of map, filter, find, some, every, reduce, sort and flatMap with a body that never returns a value.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3796",
    Group = "Reliability")]
public sealed class CallbackWithoutReturnRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) is ("map" or "filter" or "find" or "findIndex" or "findLast" or "some" or "every" or "reduce" or "reduceRight" or "sort" or "flatMap") and var name && Ts.Args(node) is [{ Kind: "arrow_function" or "function_expression" } callback, ..] && !Ts.IsAsync(callback)
            && callback.Field("body") is { Kind: "statement_block" } body && Ts.Statements(body).Count > 0 && !Ts.Own(body).Any(n => n.Kind is "throw_statement" || n.Kind == "return_statement" && n.NamedChildren.Any(c => c.Kind != "comment"))
            ? At(callback, $"This returns nothing, so {name} gets undefined for every element. Return a value, or use forEach.")
            : null;
}
