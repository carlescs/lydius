using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Assignments in conditions, arguments and other expressions (loop conditions such as <c>while ((x = read()) !=
/// -1)</c> are left out).
/// </summary>
[LydiusRule(
    "java/assignment-in-expression",
    FindingKind.Sast,
    "Assignment inside an expression",
    Severity.Low,
    "Assignments in conditions, arguments and other expressions (loop conditions such as while ((x = read()) != -1) are left out).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1121",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class AssignmentInExpressionRule() : JavaNodeRule("assignment_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Outer(node) is { } outer && outer.Kind is not ("expression_statement" or "for_statement" or "lambda_expression" or "assignment_expression" or "switch_rule" or "element_value_pair") && !node.Ancestors().TakeWhile(a => a.Kind is not ("block" or "class_body")).Any(a => a.Kind is "while_statement" or "do_statement" or "for_statement") && outer.Kind != "return_statement" ? At(node, "Easily read as a comparison. Assign on a line of its own.") : null;
}
