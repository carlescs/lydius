using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>throw new Error()</c>: the log says nothing about what went wrong.
/// </summary>
[LydiusRule(
    "typescript/error-without-message",
    FindingKind.Sast,
    "Error without a message",
    Severity.Low,
    "throw new Error(): the log says nothing about what went wrong.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7722",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class ErrorWithoutMessageRule() : TypeScriptNodeRule("new_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Callee(node) is "Error" or "TypeError" or "RangeError" or "SyntaxError" or "ReferenceError" or "EvalError" or "URIError" && (Ts.Args(node).Count == 0 || Ts.Args(node)[0].Text is "''" or "\"\"") && node.Parent?.Kind != "member_expression" ? At(node, "The log will not say what went wrong. Add a message.") : null;
}
