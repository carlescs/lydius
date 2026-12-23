using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>Promise.reject('…')</c> and <c>reject('…')</c>: there is no stack trace.
/// </summary>
[LydiusRule(
    "typescript/literal-rejected",
    FindingKind.Sast,
    "Promise rejected with a text",
    Severity.Medium,
    "Promise.reject('…') and reject('…'): there is no stack trace.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6671",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class LiteralRejectedRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Args(node) is [{ } reason] && (Ts.IsLiteral(reason) || reason.Kind is "template_string") && (Ts.Callee(node) == "Promise.reject" || node.Field("function") is { Kind: "identifier", Text: "reject" } && node.Ancestors().Any(a => a.Kind == "new_expression" && a.Field("constructor")?.Text == "Promise")) ? At(reason, "Reject with new Error(…), which has a stack trace.") : null;
}
