using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>async</c> tests and hooks that also take <c>done</c>: runners reject it, or end at whichever comes first.
/// </summary>
[LydiusRule(
    "typescript/done-and-promise",
    FindingKind.Sast,
    "Test that uses both done and async",
    Severity.Medium,
    "async tests and hooks that also take done: runners reject it, or end at whichever comes first.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-8960",
    Group = "Tests")]
public sealed class DoneAndPromiseRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        (Ts.IsTest(node) || Ts.IsHook(node)) && Ts.Callback(node) is { } body && Ts.IsAsync(body) && Ts.Parameters(body) is [var only] && Ts.ParameterName(only) is "done" or "cb" or "callback" ? At(only, "Use one of the two: await, or done.") : null;
}
