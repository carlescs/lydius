using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>cy.wait(1000)</c>, <c>page.waitForTimeout(…)</c>, <c>browser.sleep(…)</c> and <c>await new Promise((r) =&gt;
/// setTimeout(r, 1000))</c> in tests.
/// </summary>
[LydiusRule(
    "typescript/sleep-in-test",
    FindingKind.Sast,
    "Fixed wait in a test",
    Severity.Low,
    "cy.wait(1000), page.waitForTimeout(…), browser.sleep(…) and await new Promise((r) => setTimeout(r, 1000)) in tests.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2925",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class SleepInTestRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        (Ts.Callee(node) == "cy.wait" && Ts.Args(node) is [{ Kind: "number" }, ..] || Calls.CalleeName(node) == "waitForTimeout" || Ts.Callee(node) is "browser.sleep" or "browser.pause" or "driver.sleep"
            || Ts.Callee(node) is "setTimeout" && Ts.Args(node) is [{ Kind: "identifier" }, { Kind: "number" } delay] && int.TryParse(delay.Text, out var ms) && ms >= 100 && node.Ancestors().Any(a => a.Kind == "await_expression")) && Ts.IsInTest(node)
            ? At(node, "Too short on a slow machine and wasted time on a fast one. Wait for the thing itself.")
            : null;
}
