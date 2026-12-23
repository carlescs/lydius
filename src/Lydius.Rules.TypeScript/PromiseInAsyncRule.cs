using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>return Promise.resolve(a)</c> in an <c>async</c> function, which already wraps what it returns.
/// </summary>
[LydiusRule(
    "typescript/promise-in-async",
    FindingKind.Sast,
    "Promise.resolve in an async function",
    Severity.Info,
    "return Promise.resolve(a) in an async function, which already wraps what it returns.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7746",
    Group = "Async",
    IsCodeSmell = true)]
public sealed class PromiseInAsyncRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Ts.Callee(node) is ("Promise.resolve" or "Promise.reject") and var callee && node.Parent?.Kind is "return_statement" or "arrow_function" && node.Ancestors().FirstOrDefault(Calls.IsFunction) is { } function && Ts.IsAsync(function) && !function.Children.Any(c => c.Kind == "*") && !Ts.Parameters(function).Exists(p => p.Equals(node)))
        {
            return At(node, callee == "Promise.resolve" ? "The function already wraps what it returns. Return the value." : "Throw the error.");
        }

        return null;
    }
}
