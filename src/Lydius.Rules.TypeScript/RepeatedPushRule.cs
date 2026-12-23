using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>a.push(b); a.push(c);</c>, where <c>a.push(b, c)</c> does it at once. The same for <c>classList.add</c> and
/// <c>remove</c>.
/// </summary>
[LydiusRule(
    "typescript/repeated-push",
    FindingKind.Sast,
    "Several pushes in a row",
    Severity.Info,
    "a.push(b); a.push(c);, where a.push(b, c) does it at once. The same for classList.add and remove.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7778",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RepeatedPushRule() : TypeScriptNodeRule("expression_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Call(node) is { } call && Call(Ts.Sibling(node, 1)) is { } next && Ts.Callee(call) == Ts.Callee(next) && !(Call(Ts.Sibling(node, -1)) is { } before && Ts.Callee(before) == Ts.Callee(call)) ? At(Ts.Sibling(node, 1)!, $"Put both in one call: {Ts.Callee(call)}(…, …).") : null;

    private static TsNode? Call(TsNode? statement) => statement is { Kind: "expression_statement" } && statement.NamedChildren.FirstOrDefault() is { Kind: "call_expression" } call && (Calls.CalleeName(call) is "push" or "unshift" && Calls.Receiver(call)?.Text is not ("router" or "this.router" or "history" or "navigate") || Calls.CalleeName(call) is "add" or "remove" && Calls.Receiver(call)?.Text.EndsWith(".classList", StringComparison.Ordinal) == true) && !Ts.Args(call).Exists(a => a.Kind == "spread_element") ? call : null;
}
