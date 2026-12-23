using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>element.getAttribute('data-id')</c>, where <c>element.dataset.id</c> says it.
/// </summary>
[LydiusRule(
    "typescript/data-attribute-access",
    FindingKind.Sast,
    "data- attribute read by its name",
    Severity.Info,
    "element.getAttribute('data-id'), where element.dataset.id says it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7761",
    Group = "Modernization",
    IsCodeSmell = true)]
public sealed class DataAttributeAccessRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) is "getAttribute" or "setAttribute" or "removeAttribute" or "hasAttribute" && Ts.Args(node) is [{ Kind: "string" } name, ..] && name.Text.Trim('\'', '"') is ['d', 'a', 't', 'a', '-', >= 'a' and <= 'z', ..] ? At(node, "Use dataset.") : null;
}
