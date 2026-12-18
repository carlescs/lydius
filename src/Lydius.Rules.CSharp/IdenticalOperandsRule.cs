using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Comparisons, logical and arithmetic operators with the same expression on both sides (<c>a == a</c>,
/// <c>x &amp;&amp; x</c>, <c>n - n</c>): the result is fixed, so the code almost always meant another operand
/// (CWE-480). Operands with side effects (calls, increments) are left alone, as is <c>f != f</c> on a floating-point
/// value, the usual NaN test.
/// </summary>
[LydiusRule(
    "csharp/identical-operands",
    FindingKind.Sast,
    "Identical operands",
    Severity.Medium,
    "Comparisons, logical and arithmetic operators with the same expression on both sides, whose result is fixed.",
    HelpUri = "https://cwe.mitre.org/data/definitions/480.html",
    Group = "Reliability")]
public sealed class IdenticalOperandsRule : ICSharpRule
{
    private static readonly HashSet<SyntaxKind> Kinds =
    [
        SyntaxKind.EqualsExpression, SyntaxKind.NotEqualsExpression, SyntaxKind.LessThanExpression,
        SyntaxKind.LessThanOrEqualExpression, SyntaxKind.GreaterThanExpression, SyntaxKind.GreaterThanOrEqualExpression,
        SyntaxKind.LogicalAndExpression, SyntaxKind.LogicalOrExpression, SyntaxKind.BitwiseAndExpression,
        SyntaxKind.BitwiseOrExpression, SyntaxKind.ExclusiveOrExpression, SyntaxKind.SubtractExpression,
        SyntaxKind.DivideExpression, SyntaxKind.ModuloExpression, SyntaxKind.CoalesceExpression,
    ];

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var binary in root.DescendantNodes().OfType<BinaryExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (!Kinds.Contains(binary.Kind())
                || !Expressions.AreSame(binary.Left, binary.Right)
                || !Expressions.IsSideEffectFree(binary.Left)
                || IsNaNTest(binary, model, ct))
            {
                continue;
            }

            yield return new RuleMatch(
                binary,
                $"Both sides of '{binary.OperatorToken.ValueText}' are '{Expressions.Unwrap(binary.Left)}', so the result never changes (CWE-480). Check whether one side should be another expression.");
        }
    }

    private static bool IsNaNTest(BinaryExpressionSyntax binary, SemanticModel model, CancellationToken ct) =>
        binary.Kind() is SyntaxKind.EqualsExpression or SyntaxKind.NotEqualsExpression
        && Expressions.IsFloatingPoint(model.GetTypeInfo(binary.Left, ct).Type);
}
