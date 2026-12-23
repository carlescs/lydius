using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>Promise.all([a])</c>: await the promise itself.
/// </summary>
[LydiusRule(
    "typescript/promise-of-one",
    FindingKind.Sast,
    "Promise.all with one promise",
    Severity.Info,
    "Promise.all([a]): await the promise itself.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7738",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class PromiseOfOneRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Callee(node) is "Promise.all" or "Promise.any" or "Promise.race" && Ts.Args(node) is [{ Kind: "array" } list] && list.NamedChildren.Where(c => c.Kind != "comment").ToList() is [{ Kind: not "spread_element" }] ? At(node, "Await the promise itself.") : null;
}
