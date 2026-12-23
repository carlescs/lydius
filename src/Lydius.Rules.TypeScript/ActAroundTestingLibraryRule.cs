using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>act(() =&gt; { render(…) })</c>, <c>fireEvent</c> and <c>userEvent</c> in <c>act</c>: they already do it.
/// </summary>
[LydiusRule(
    "typescript/act-around-testing-library",
    FindingKind.Sast,
    "act around Testing Library calls",
    Severity.Info,
    "act(() => { render(…) }), fireEvent and userEvent in act: they already do it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-8980",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class ActAroundTestingLibraryRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Callee(node) == "act" && Ts.Args(node) is [{ } callback] && Calls.IsFunction(callback) && callback.Field("body") is { } body && Ts.Statements(body) is { Count: > 0 } statements && statements.TrueForAll(s => (s.Kind == "expression_statement" ? s.NamedChildren.First() : s) is { } e && TsSyntaxTree.Unwrap(e) is { Kind: "call_expression" } call && Ts.Root(call) is "render" or "fireEvent" or "userEvent" or "user")
            ? At(node, "Testing Library wraps this in act itself. Remove act.")
            : null;
}
