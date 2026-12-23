using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>a != null ? a : b</c>, and <c>if (a == null) { a = b; }</c>.
/// </summary>
[LydiusRule(
    "csharp/roundabout-null-default",
    FindingKind.Sast,
    "Condition that says ?? or ??=",
    Severity.Info,
    "a != null ? a : b, and if (a == null) { a = b; }.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3240",
    Group = "Modernization",
    IsCodeSmell = true)]
public sealed class RoundaboutNullDefaultRule : CSharpNodeRule<SyntaxNode>
{
    protected override RuleMatch? Check(SyntaxNode node, SemanticModel model, CancellationToken ct) =>
        node switch
        {
            ConditionalExpressionSyntax { Condition: BinaryExpressionSyntax check } choice when Tested(check) is { } value && Expressions.IsSideEffectFree(value) && (check.IsKind(SyntaxKind.NotEqualsExpression) && Expressions.AreSame(Expressions.Unwrap(choice.WhenTrue), value) || check.IsKind(SyntaxKind.EqualsExpression) && Expressions.AreSame(Expressions.Unwrap(choice.WhenFalse), value)) => At(node, $"Write {value} ?? …."),
            IfStatementSyntax { Else: null, Condition: BinaryExpressionSyntax check } statement when check.IsKind(SyntaxKind.EqualsExpression) && Tested(check) is { } value && Expressions.IsSideEffectFree(value) && Facts.Statements(statement.Statement) is [ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression } assignment }] && Expressions.AreSame(assignment.Left, value) => At(node, $"Write {value} ??= …."),
            _ => null,
        };

    private static ExpressionSyntax? Tested(BinaryExpressionSyntax check) => check.Right.IsKind(SyntaxKind.NullLiteralExpression) ? Expressions.Unwrap(check.Left) : null;
}
