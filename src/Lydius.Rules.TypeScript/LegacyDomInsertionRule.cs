using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>insertBefore</c>, <c>replaceChild</c> and <c>insertAdjacentElement</c>, where <c>before</c>, <c>replaceWith</c>
/// and <c>append</c> read better.
/// </summary>
[LydiusRule(
    "typescript/legacy-dom-insertion",
    FindingKind.Sast,
    "Old way to insert or replace an element",
    Severity.Info,
    "insertBefore, replaceChild and insertAdjacentElement, where before, replaceWith and append read better.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7768",
    Group = "Modernization",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class LegacyDomInsertionRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) is "insertBefore" or "replaceChild" && Ts.Args(node).Count == 2 || Calls.CalleeName(node) == "insertAdjacentElement" ? At(node, "Use before, after, append, prepend or replaceWith.") : null;
}
