using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// React hooks (<c>useState</c>, <c>useEffect</c>…) in an <c>if</c>, a loop, a nested function or after an early
/// <c>return</c>: React tells them apart by their order.
/// </summary>
[LydiusRule(
    "typescript/conditional-hook",
    FindingKind.Sast,
    "Hook called in a condition or loop",
    Severity.High,
    "React hooks (useState, useEffect…) in an if, a loop, a nested function or after an early return: React tells them apart by their order.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6440",
    Group = "React")]
public sealed class ConditionalHookRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        HookName(node) && Calls.EnclosingFunction(node) is { } function && IsComponentOrHook(function) && (node.Ancestors().TakeWhile(a => !a.Equals(function)).Any(a => a.Kind is "if_statement" or "for_statement" or "for_in_statement" or "while_statement" or "do_statement" or "switch_case" or "try_statement" || a.Kind == "ternary_expression" && a.Field("condition") is { } condition && node.StartIndex >= condition.EndIndex || a.Kind == "binary_expression" && Ts.Op(a) is "&&" or "||" && node.StartIndex >= a.Field("right")!.StartIndex)
            || function.Field("body") is { } body && Ts.Own(body).Any(r => r.Kind == "return_statement" && r.EndIndex < node.StartIndex))
            ? At(node, "React tells hooks apart by their order, which changes here. Call it at the top of the component.")
            : null;

    private static bool HookName(TsNode call) => Calls.CalleeName(call) is ['u', 's', 'e', >= 'A' and <= 'Z', ..] && call.Field("function") is { } callee && (callee.Kind == "identifier" || callee.Field("object")?.Text == "React")
        && call.Tree.Imports.Values.Any(i => i.Module is "react" or "preact/hooks" or "preact");

    private static bool IsComponentOrHook(TsNode function) => Calls.FunctionName(function) is { Length: > 0 } name && (char.IsAsciiLetterUpper(name[0]) || name.StartsWith("use", StringComparison.Ordinal));
}
