using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>return</c>, <c>throw</c>, <c>break</c> or <c>continue</c> in <c>finally</c>: it drops the exception, or the
/// value, on its way out.
/// </summary>
[LydiusRule(
    "java/jump-in-finally",
    FindingKind.Sast,
    "Jump in a finally block",
    Severity.Medium,
    "return, throw, break or continue in finally: it drops the exception, or the value, on its way out.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1143",
    Group = "Reliability")]
public sealed class JumpInFinallyRule() : JavaNodeRule("return_statement", "throw_statement", "break_statement", "continue_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        foreach (var ancestor in node.Ancestors())
        {
            if (ancestor.Kind == "finally_clause")
            {
                return At(node, "This drops the exception or value on its way out. Move it after the try.");
            }

            if (ancestor.Kind is "lambda_expression" or "class_body" or "method_declaration" || node.Kind is "break_statement" or "continue_statement" && (J.IsLoop(ancestor) || ancestor.Kind == "switch_expression" && node.Kind == "break_statement") || node.Kind == "throw_statement" && ancestor.Kind is "try_statement" && ancestor.Ancestors().Any(a => a.Kind == "finally_clause"))
            {
                return null;
            }
        }

        return null;
    }
}
