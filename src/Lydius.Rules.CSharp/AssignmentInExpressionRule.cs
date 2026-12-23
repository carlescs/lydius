using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Assignments used as a value inside a condition or a call, where they read as a comparison (chains such as <c>a = b
/// = 0</c>, <c>??=</c>, lambdas and <c>while</c> loops are left out).
/// </summary>
[LydiusRule(
    "csharp/assignment-in-expression",
    FindingKind.Sast,
    "Assignment inside an expression",
    Severity.Low,
    "Assignments used as a value inside a condition or a call, where they read as a comparison (chains such as a = b = 0, ??=, lambdas and while loops are left out).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1121",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class AssignmentInExpressionRule : CSharpNodeRule<AssignmentExpressionSyntax>
{
    protected override RuleMatch? Check(AssignmentExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.IsKind(SyntaxKind.SimpleAssignmentExpression) && !node.Ancestors().TakeWhile(a => a is not StatementSyntax).Any(a => a is InitializerExpressionSyntax or WithExpressionSyntax or AssignmentExpressionSyntax)
            && (node.Parent switch { ParenthesizedExpressionSyntax p => p.Parent, var other => other }) is IfStatementSyntax or ArgumentSyntax or BinaryExpressionSyntax or ConditionalExpressionSyntax
            && !node.Ancestors().Any(a => a is WhileStatementSyntax w && w.Condition.Span.Contains(node.Span))
            ? At(node, "This assigns inside an expression, which reads as a comparison. Assign on a line of its own.")
            : null;
}
