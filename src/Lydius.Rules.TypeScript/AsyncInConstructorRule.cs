using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Promises started in a constructor with <c>.then(…)</c> or an <c>async</c> function called at once: nobody can wait
/// for them.
/// </summary>
[LydiusRule(
    "typescript/async-in-constructor",
    FindingKind.Sast,
    "Asynchronous work in a constructor",
    Severity.Low,
    "Promises started in a constructor with .then(…) or an async function called at once: nobody can wait for them.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7059",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class AsyncInConstructorRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.EnclosingFunction(node) is { Kind: "method_definition" } method && method.Field("name")?.Text == "constructor" && (Calls.CalleeName(node) == "then" && node.Ancestors().TakeWhile(a => !a.Equals(method)).Any(a => a.Kind == "expression_statement") || node.Field("function") is { } callee && Ts.Inner(callee) is { } function && Calls.IsFunction(function) && Ts.IsAsync(function))
            ? At(node, "Whoever creates the object cannot tell when this is done. Use a static async method that creates it.")
            : null;
}
