using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>while (true)</c> and <c>for (;;)</c> loops without <c>break</c>, <c>return</c>, <c>throw</c>, <c>await</c> or
/// <c>yield</c>.
/// </summary>
[LydiusRule(
    "typescript/infinite-loop",
    FindingKind.Sast,
    "Loop without an end",
    Severity.High,
    "while (true) and for (;;) loops without break, return, throw, await or yield.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2189",
    Group = "Reliability")]
public sealed class InfiniteLoopRule() : TypeScriptNodeRule("while_statement", "for_statement", "do_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        IsAlways(node) && node.Field("body") is { } body && !Ts.Own(body).Append(body).Any(n => n.Kind is "return_statement" or "throw_statement" or "await_expression" or "yield_expression" || n.Kind == "break_statement" || n.Kind == "call_expression" && Ts.Callee(n) is "process.exit" or "Deno.exit")
            ? At(node, "Nothing ends this loop. Add a condition or a break.")
            : null;

    private static bool IsAlways(TsNode loop) => loop.Field("condition") is not { } condition ? loop.Kind == "for_statement" : Ts.Inner(condition) is { Kind: "true" or "empty_statement" } or { Kind: "number", Text: "1" };
}
