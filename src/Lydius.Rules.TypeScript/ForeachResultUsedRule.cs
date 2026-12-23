using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>const x = list.forEach(…)</c> and <c>return</c>ed chains such as <c>list.forEach(…).filter(…)</c>:
/// <c>forEach</c> returns <c>undefined</c>.
/// </summary>
[LydiusRule(
    "typescript/foreach-result-used",
    FindingKind.Sast,
    "Result of forEach used",
    Severity.High,
    "const x = list.forEach(…) and returned chains such as list.forEach(…).filter(…): forEach returns undefined.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3699",
    Group = "Reliability")]
public sealed class ForeachResultUsedRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) == "forEach" && Ts.Args(node) is [var callback] && Calls.IsFunction(callback) && node.Parent is { Kind: "variable_declarator" or "member_expression" or "assignment_expression" or "for_in_statement" or "spread_element" } ? At(node, "forEach returns undefined. Use map or filter.") : null;
}
