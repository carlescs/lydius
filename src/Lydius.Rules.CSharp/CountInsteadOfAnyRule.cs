using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// LINQ's <c>Count()</c> compared with zero: it goes through the whole sequence, while <c>Any()</c> stops at the
/// first element.
/// </summary>
[LydiusRule(
    "csharp/count-instead-of-any",
    FindingKind.Sast,
    "Counting to know whether there are any",
    Severity.Low,
    "LINQ's Count() compared with zero: it goes through the whole sequence, while Any() stops at the first element.",
    HelpUri = "https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca1827",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class CountInsteadOfAnyRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (Facts.CalledName(node) is not ("Count" or "LongCount") || !Facts.IsMethodOf(Facts.Method(node, model, ct), "System.Linq.Enumerable") || node.Parent is not BinaryExpressionSyntax comparison)
        {
            return null;
        }

        var other = comparison.Left == node ? comparison.Right : comparison.Left;
        var kind = comparison.Left == node ? comparison.Kind() : Flip(comparison.Kind());
        var constant = Expressions.IntegerConstant(other, model, ct);
        return (constant, kind) is (0, SyntaxKind.EqualsExpression or SyntaxKind.NotEqualsExpression or SyntaxKind.GreaterThanExpression) or (1, SyntaxKind.GreaterThanOrEqualExpression or SyntaxKind.LessThanExpression)
            ? At(comparison, "Count() goes through every element to answer yes or no. Use Any().")
            : null;
    }

    private static SyntaxKind Flip(SyntaxKind kind) => kind switch
    {
        SyntaxKind.LessThanExpression => SyntaxKind.GreaterThanExpression,
        SyntaxKind.LessThanOrEqualExpression => SyntaxKind.GreaterThanOrEqualExpression,
        SyntaxKind.GreaterThanExpression => SyntaxKind.LessThanExpression,
        SyntaxKind.GreaterThanOrEqualExpression => SyntaxKind.LessThanOrEqualExpression,
        _ => kind,
    };
}
