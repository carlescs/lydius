using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>x != null &amp;&amp; x is T</c>: <c>is</c> is already false for <c>null</c>.
/// </summary>
[LydiusRule(
    "csharp/null-check-with-is",
    FindingKind.Sast,
    "Null check next to a type test",
    Severity.Info,
    "x != null && x is T: is is already false for null.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4201",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class NullCheckWithIsRule : CSharpNodeRule<BinaryExpressionSyntax>
{
    protected override RuleMatch? Check(BinaryExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.IsKind(SyntaxKind.LogicalAndExpression) && Checked(node.Left) is { } value && (Expressions.Unwrap(node.Right) switch
            {
                BinaryExpressionSyntax { RawKind: (int)SyntaxKind.IsExpression } test => test.Left,
                IsPatternExpressionSyntax { Pattern: DeclarationPatternSyntax or RecursivePatternSyntax or ConstantPatternSyntax { Expression: not LiteralExpressionSyntax { RawKind: (int)SyntaxKind.NullLiteralExpression } } } test => test.Expression,
                _ => null,
            }) is { } tested && Expressions.AreSame(value, tested)
            ? At(node, "is does not match null, so the null check adds nothing.")
            : null;

    private static ExpressionSyntax? Checked(ExpressionSyntax expression) => Expressions.Unwrap(expression) switch
    {
        BinaryExpressionSyntax { RawKind: (int)SyntaxKind.NotEqualsExpression, Right: LiteralExpressionSyntax { RawKind: (int)SyntaxKind.NullLiteralExpression } } check => check.Left,
        IsPatternExpressionSyntax { Pattern: UnaryPatternSyntax { Pattern: ConstantPatternSyntax { Expression: LiteralExpressionSyntax { RawKind: (int)SyntaxKind.NullLiteralExpression } } } } check => check.Expression,
        _ => null,
    };
}
