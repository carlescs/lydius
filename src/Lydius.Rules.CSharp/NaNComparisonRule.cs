using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Comparisons with <c>double.NaN</c>, <c>float.NaN</c> or <c>Half.NaN</c> (<c>x == double.NaN</c>): NaN is unequal
/// to everything, itself included, so <c>==</c> is always false and <c>!=</c> always true (CWE-570, CWE-571). Use
/// <c>double.IsNaN(x)</c>.
/// </summary>
[LydiusRule(
    "csharp/nan-comparison",
    FindingKind.Sast,
    "Comparison with NaN",
    Severity.Medium,
    "Comparisons with double.NaN or float.NaN, which always give the same result.",
    HelpUri = "https://cwe.mitre.org/data/definitions/570.html",
    Group = "Reliability")]
public sealed class NaNComparisonRule : ICSharpRule
{
    private static readonly HashSet<SyntaxKind> Comparisons =
    [
        SyntaxKind.EqualsExpression, SyntaxKind.NotEqualsExpression, SyntaxKind.LessThanExpression,
        SyntaxKind.LessThanOrEqualExpression, SyntaxKind.GreaterThanExpression, SyntaxKind.GreaterThanOrEqualExpression,
    ];

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var binary in root.DescendantNodes().OfType<BinaryExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (Comparisons.Contains(binary.Kind()) && (IsNaN(binary.Left, model, ct) || IsNaN(binary.Right, model, ct)))
            {
                var always = binary.IsKind(SyntaxKind.NotEqualsExpression);
                yield return new RuleMatch(
                    binary,
                    $"NaN is unequal to every value, itself included, so '{binary}' is always {(always ? "true" : "false")} (CWE-{(always ? 571 : 570)}). Use double.IsNaN (or float.IsNaN) instead.");
            }
        }
    }

    private static bool IsNaN(ExpressionSyntax expression, SemanticModel model, CancellationToken ct)
    {
        if (Expressions.NameOf(expression) != "NaN" || Expressions.Unwrap(expression) is not MemberAccessExpressionSyntax access)
        {
            return false;
        }

        if (model.GetSymbolInfo(access, ct).Symbol is IFieldSymbol field)
        {
            return Expressions.IsFloatingPoint(field.ContainingType);
        }

        return access.Expression is PredefinedTypeSyntax or IdentifierNameSyntax { Identifier.ValueText: "Double" or "Single" or "Half" }
            || access.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Double" or "Single" or "Half" };
    }
}
