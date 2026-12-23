using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>'text'(…)</c>, <c>1(…)</c> or `<c> 'a'</c>…<c> </c>`: usually a comma is missing.
/// </summary>
[LydiusRule(
    "typescript/literal-called",
    FindingKind.Sast,
    "Literal called as a function",
    Severity.High,
    "'text'(…), 1(…) or  'a'… : usually a comma is missing.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6958",
    Group = "Reliability")]
public sealed class LiteralCalledRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("function") is { Kind: "string" or "number" or "true" or "false" or "null" or "array" or "object" or "template_string" or "regex" } callee ? At(callee, "This is not a function, so this throws. A comma or operator is missing before it.") : null;
}
