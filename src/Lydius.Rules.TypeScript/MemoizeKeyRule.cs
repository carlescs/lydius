using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Lodash's <c>memoize</c> of a function with several parameters and no key function.
/// </summary>
[LydiusRule(
    "typescript/memoize-key",
    FindingKind.Sast,
    "memoize that only looks at the first argument",
    Severity.Medium,
    "Lodash's memoize of a function with several parameters and no key function.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-8932",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class MemoizeKeyRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("function") is { } callee && node.Tree.Resolve(callee) is { Module: "lodash" or "underscore" or "lodash-es", Name: "memoize" } or { Module: "lodash/memoize" } or { Module: "lodash.memoize" } && Ts.Args(node) is [{ } function] && Calls.IsFunction(function) && Ts.Parameters(function).Count > 1
            ? At(node, "Calls that differ in the second argument get the same answer. Pass a function that makes the key.")
            : null;
}
