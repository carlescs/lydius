using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Boolean literals in expressions like <c>x == true</c>, <c>x != false</c>, <c>x &amp;&amp; true</c>,
/// <c>x || false</c> or <c>flag ? true : false</c> add noise without changing the value. Nullable booleans
/// (<c>bool?</c>) are excluded because comparing them with <c>true</c> or <c>false</c> is meaningful.
/// </summary>
[LydiusRule(
    "csharp/redundant-boolean-literal",
    FindingKind.Sast,
    "Redundant boolean literal",
    Severity.Low,
    "Boolean expressions that compare with or combine with true or false unnecessarily.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1125",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantBooleanLiteralRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();
            if (node is BinaryExpressionSyntax binary && IsRedundantBinary(binary, model, ct))
            {
                yield return new RuleMatch(
                    binary,
                    "Remove the redundant boolean literal from this expression.");
            }
            else if (node is ConditionalExpressionSyntax ternary && IsRedundantTernary(ternary))
            {
                yield return new RuleMatch(
                    ternary,
                    "Simplify this conditional expression instead of returning true or false literals.");
            }
        }
    }

    private static bool IsRedundantBinary(BinaryExpressionSyntax binary, SemanticModel model, CancellationToken ct)
    {
        var kind = binary.Kind();
        if (kind is not (SyntaxKind.EqualsExpression
            or SyntaxKind.NotEqualsExpression
            or SyntaxKind.LogicalAndExpression
            or SyntaxKind.LogicalOrExpression))
        {
            return false;
        }

        if (!IsBoolLiteral(binary.Left) && !IsBoolLiteral(binary.Right))
        {
            return false;
        }

        if (kind is SyntaxKind.EqualsExpression or SyntaxKind.NotEqualsExpression)
        {
            var other = IsBoolLiteral(binary.Left) ? binary.Right : binary.Left;
            if (IsNullableOrUnknown(other, model, ct))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsNullableOrUnknown(ExpressionSyntax expr, SemanticModel model, CancellationToken ct)
    {
        var type = model.GetTypeInfo(expr, ct).Type;
        return type is not { SpecialType: SpecialType.System_Boolean };
    }

    private static bool IsRedundantTernary(ConditionalExpressionSyntax ternary) =>
        IsBoolLiteral(ternary.WhenTrue) && IsBoolLiteral(ternary.WhenFalse);

    private static bool IsBoolLiteral(ExpressionSyntax expr) =>
        expr.Kind() is SyntaxKind.TrueLiteralExpression or SyntaxKind.FalseLiteralExpression;
}
