using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>screen.debug()</c>, <c>cy.pause()</c>, <c>cy.debug()</c>, <c>page.pause()</c> and <c>browser.debug()</c>.
/// </summary>
[LydiusRule(
    "typescript/debug-command-in-test",
    FindingKind.Sast,
    "Debugging call left in a test",
    Severity.Medium,
    "screen.debug(), cy.pause(), cy.debug(), page.pause() and browser.debug().",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-8959",
    Group = "Tests")]
public sealed class DebugCommandInTestRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Callee(node) is "screen.debug" or "cy.pause" or "cy.debug" or "page.pause" or "browser.debug" or "screen.logTestingPlaygroundURL" || Calls.CalleeName(node) is "debug" or "pause" && Ts.Root(node) == "cy" ? At(node, "This was for looking into a failure. Remove it.") : null;
}
