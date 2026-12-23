using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>return</c>, <c>throw</c>, <c>break</c> or <c>continue</c> in a <c>finally</c> block: it drops the exception, or
/// the value, on its way out.
/// </summary>
[LydiusRule(
    "typescript/jump-in-finally",
    FindingKind.Sast,
    "Jump out of a finally block",
    Severity.Medium,
    "return, throw, break or continue in a finally block: it drops the exception, or the value, on its way out.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1143",
    Group = "Reliability")]
public sealed class JumpInFinallyRule() : TypeScriptNodeRule("return_statement", "throw_statement", "break_statement", "continue_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Ancestors().TakeWhile(a => !Calls.IsFunction(a) && (node.Kind is not ("break_statement" or "continue_statement") || a.Kind is not ("for_statement" or "for_in_statement" or "while_statement" or "do_statement" or "switch_statement")))
            .Any(a => a.Kind == "finally_clause") ? At(node, "This drops the exception or result on its way out. Move it after the try statement.") : null;
}
