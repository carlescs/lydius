using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Negating a comparison or type check such as <c>!(a == b)</c>, <c>!(a &gt; b)</c> or <c>!(x is string)</c>
/// is harder to read than using the opposite operator (<c>!=</c>, <c>&lt;=</c>, <c>is not</c>). Relational
/// comparisons on floating-point values are excluded because of <c>NaN</c> semantics.
/// </summary>
[LydiusRule(
    "csharp/inverted-boolean-check",
    FindingKind.Sast,
    "Inverted boolean check",
    Severity.Low,
    "Negated comparisons or type checks such as !(a == b) instead of a != b.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1940",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class InvertedBooleanCheckRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var prefix in root.DescendantNodes().OfType<PrefixUnaryExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (!prefix.IsKind(SyntaxKind.LogicalNotExpression))
            {
                continue;
            }

            if (prefix.Operand is not ParenthesizedExpressionSyntax { Expression: var inner })
            {
                continue;
            }

            if (OppositeOperator(inner, model, ct) is { } opposite)
            {
                yield return new RuleMatch(
                    prefix,
                    $"Use '{opposite}' directly instead of negating the comparison.");
            }
        }
    }

    private static string? OppositeOperator(ExpressionSyntax inner, SemanticModel model, CancellationToken ct)
    {
        if (inner is IsPatternExpressionSyntax)
        {
            return "is not";
        }

        if (inner is not BinaryExpressionSyntax binary)
        {
            return null;
        }

        return binary.Kind() switch
        {
            SyntaxKind.IsExpression => "is not",
            SyntaxKind.EqualsExpression => "!=",
            SyntaxKind.NotEqualsExpression => "==",
            SyntaxKind.LessThanExpression when !IsFloatingPoint(binary, model, ct) => ">=",
            SyntaxKind.LessThanOrEqualExpression when !IsFloatingPoint(binary, model, ct) => ">",
            SyntaxKind.GreaterThanExpression when !IsFloatingPoint(binary, model, ct) => "<=",
            SyntaxKind.GreaterThanOrEqualExpression when !IsFloatingPoint(binary, model, ct) => "<",
            _ => null,
        };
    }

    private static bool IsFloatingPoint(BinaryExpressionSyntax binary, SemanticModel model, CancellationToken ct) =>
        IsFloatType(model.GetTypeInfo(binary.Left, ct).Type) || IsFloatType(model.GetTypeInfo(binary.Right, ct).Type);

    private static bool IsFloatType(ITypeSymbol? type) =>
        type is { SpecialType: SpecialType.System_Single or SpecialType.System_Double };
}
