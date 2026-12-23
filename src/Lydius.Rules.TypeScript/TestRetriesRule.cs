using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>jest.retryTimes</c>, <c>this.retries(…)</c> and <c>retry:</c> options hide tests that sometimes fail.
/// </summary>
[LydiusRule(
    "typescript/test-retries",
    FindingKind.Sast,
    "Test run again until it passes",
    Severity.Low,
    "jest.retryTimes, this.retries(…) and retry: options hide tests that sometimes fail.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-5973",
    Group = "Tests",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class TestRetriesRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Callee(node) is "jest.retryTimes" or "this.retries" && Ts.Args(node) is [{ Kind: "number", Text: not "0" }, ..] ? At(node, "This hides a test that sometimes fails. Find out why it does.") : null;
}
