using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>cy.get(…).then(($e) =&gt; { expect($e)… })</c>: <c>then</c> runs once, <c>should</c> until it passes.
/// </summary>
[LydiusRule(
    "typescript/cypress-non-retryable",
    FindingKind.Sast,
    "Cypress assertion that is not tried again",
    Severity.Info,
    "cy.get(…).then(($e) => { expect($e)… }): then runs once, should until it passes.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-9162",
    Group = "Tests",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class CypressNonRetryableRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) == "then" && Ts.Root(node) == "cy" && Ts.Args(node) is [{ } callback] && Calls.IsFunction(callback) && callback.Field("body") is { Kind: "statement_block" } body && Ts.Statements(body) is { Count: > 0 } statements && statements.TrueForAll(s => s.NamedChildren.FirstOrDefault() is { } e && Ts.Expectation(e) is not null)
            ? At(node, "then runs once. Use should, which tries until it passes.")
            : null;
}
