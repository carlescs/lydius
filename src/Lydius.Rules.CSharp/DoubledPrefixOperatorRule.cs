using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>!!x</c> and <c>~~x</c> (also with parentheses, <c>!(!x)</c>): the second operator undoes the first, so the
/// expression is just <c>x</c>, and usually one operator is a typo (CWE-480).
/// </summary>
[LydiusRule(
    "csharp/doubled-prefix-operator",
    FindingKind.Sast,
    "Doubled prefix operator",
    Severity.Low,
    "!!x and ~~x, where the second operator undoes the first.",
    HelpUri = "https://cwe.mitre.org/data/definitions/480.html",
    Group = "Reliability")]
public sealed class DoubledPrefixOperatorRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var outer in root.DescendantNodes().OfType<PrefixUnaryExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (outer.Kind() is not (SyntaxKind.LogicalNotExpression or SyntaxKind.BitwiseNotExpression)
                || Expressions.Unwrap(outer.Operand) is not PrefixUnaryExpressionSyntax doubled
                || !doubled.IsKind(outer.Kind())
                || IsInsideSameOperator(outer))
            {
                continue;
            }

            var op = outer.OperatorToken.ValueText;
            yield return new RuleMatch(
                outer,
                $"'{op}{op}' cancels itself out, so this is just '{Expressions.Unwrap(doubled.Operand)}' (CWE-480). Remove both operators, or keep one if a single '{op}' was meant.");
        }
    }

    /// <summary>For <c>!!!x</c>, report the outermost pair only.</summary>
    private static bool IsInsideSameOperator(PrefixUnaryExpressionSyntax node)
    {
        var parent = node.Parent;
        while (parent is ParenthesizedExpressionSyntax)
        {
            parent = parent.Parent;
        }

        return parent is PrefixUnaryExpressionSyntax outer && outer.IsKind(node.Kind());
    }
}
