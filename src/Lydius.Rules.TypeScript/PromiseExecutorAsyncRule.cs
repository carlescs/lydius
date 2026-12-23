using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>new Promise(async …)</c>, and <c>async</c> callbacks of <c>forEach</c>, <c>filter</c>, <c>some</c>,
/// <c>every</c> and <c>sort</c>: errors are lost, or the promise counts as true.
/// </summary>
[LydiusRule(
    "typescript/promise-executor-async",
    FindingKind.Sast,
    "async function where nobody waits for it",
    Severity.Medium,
    "new Promise(async …), and async callbacks of forEach, filter, some, every and sort: errors are lost, or the promise counts as true.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6544",
    Group = "Reliability")]
public sealed class PromiseExecutorAsyncRule() : TypeScriptNodeRule("arrow_function", "function_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Ts.IsAsync(node) && node.Parent is { Kind: "arguments", Parent: { } call } && (call.Kind == "new_expression" && call.Field("constructor")?.Text == "Promise"
            || call.Kind == "call_expression" && call.Field("function")?.Kind == "member_expression" && Calls.CalleeName(call) is "forEach" or "filter" or "some" or "every" or "sort" or "find" or "findIndex" && !Ts.IsInTest(call)))
        {
            return At(node, call.Kind == "new_expression" ? "Errors thrown here are lost: the promise never settles. Await outside, or leave async out." : $"{Calls.CalleeName(call)} does not wait for promises. Use for … of with await, or await Promise.all(list.map(…)).");
        }

        return null;
    }
}
