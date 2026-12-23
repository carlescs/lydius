using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>click({ force: true })</c> in Playwright and Cypress tests: it works on elements a user cannot reach.
/// </summary>
[LydiusRule(
    "typescript/forced-interaction",
    FindingKind.Sast,
    "Interaction that skips the checks",
    Severity.Low,
    "click({ force: true }) in Playwright and Cypress tests: it works on elements a user cannot reach.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-8783",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class ForcedInteractionRule() : TypeScriptNodeRule("pair")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("key")?.Text == "force" && node.Field("value")?.Kind == "true" && node.Parent?.Parent is { Kind: "arguments", Parent: { } call } && Calls.CalleeName(call) is "click" or "dblclick" or "check" or "uncheck" or "type" or "hover" or "tap" or "select" or "selectOption" or "fill" or "dragTo" or "clear" or "trigger" ? At(node, "A user could not do this. Fix what covers the element, or wait for it.") : null;
}
