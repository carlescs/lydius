using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Assignments in conditions, arguments and other expressions (<c>while ((m = next()))</c>, chained assignments and
/// those in double parentheses are left out).
/// </summary>
[LydiusRule(
    "typescript/assignment-in-expression",
    FindingKind.Sast,
    "Assignment inside an expression",
    Severity.Low,
    "Assignments in conditions, arguments and other expressions (while ((m = next())), chained assignments and those in double parentheses are left out).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1121",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class AssignmentInExpressionRule() : TypeScriptNodeRule("assignment_expression", "augmented_assignment_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent is { } parent && !(parent.Kind == "parenthesized_expression" && parent.Parent is { Kind: "if_statement" or "while_statement" or "do_statement" or "binary_expression" or "unary_expression" or "parenthesized_expression" } user && (IsLoop(user) || user.Kind == "parenthesized_expression")) && Holder(node) is { Kind: "if_statement" or "arguments" or "binary_expression" or "ternary_expression" or "return_statement" or "variable_declarator" or "pair" or "array" or "member_expression" } holder
            && !(holder.Kind is "binary_expression" && Ts.Op(holder) is "&&" or "||" or "??" && holder.Parent?.Kind is "expression_statement" or "arrow_function") && !(holder.Kind == "return_statement" && parent.Kind == "parenthesized_expression") && !(holder.Kind == "ternary_expression" && holder.Parent?.Kind == "expression_statement")
            ? At(node, "Easy to miss, or to mistake for a comparison. Put it on a line of its own.")
            : null;

    private static TsNode? Holder(TsNode node)
    {
        var parent = node.Parent;
        while (parent?.Kind == "parenthesized_expression")
        {
            parent = parent.Parent;
        }

        return parent;
    }

    private static bool IsLoop(TsNode user)
    {
        TsNode? current = user;
        while (current?.Kind is "binary_expression" or "unary_expression" or "parenthesized_expression")
        {
            current = current.Parent;
        }

        return current?.Kind is "while_statement" or "do_statement" or "for_statement";
    }
}
