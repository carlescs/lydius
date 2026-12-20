using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>x =+ y</c>, <c>x =- y</c> and <c>x =! y</c>: an assignment of a unary plus, minus or not, written so it reads like
/// <c>+=</c>, <c>-=</c> or <c>!=</c> typed the wrong way round (CWE-480). Reported when the unary operator touches the
/// <c>=</c> and is followed by a space; <c>x = -y</c> and <c>x=-1</c> are not.
/// </summary>
[LydiusRule(
    "csharp/reversed-operator",
    FindingKind.Sast,
    "Reversed operator",
    Severity.Medium,
    "Assignments written =+, =- or =!, which look like a mistyped +=, -= or !=.",
    HelpUri = "https://cwe.mitre.org/data/definitions/480.html",
    Group = "Reliability")]
public sealed class ReversedOperatorRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var assignment in root.DescendantNodes().OfType<AssignmentExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)
                && assignment.Right is PrefixUnaryExpressionSyntax unary
                && unary.Kind() is SyntaxKind.UnaryPlusExpression or SyntaxKind.UnaryMinusExpression or SyntaxKind.LogicalNotExpression
                && assignment.OperatorToken.Span.End == unary.OperatorToken.SpanStart
                && unary.OperatorToken.TrailingTrivia.Any(t => t.IsKind(SyntaxKind.WhitespaceTrivia)))
            {
                var op = unary.OperatorToken.ValueText;
                var meant = op == "!" ? "!=" : op + "=";
                yield return new RuleMatch(
                    assignment,
                    $"'={op}' assigns '{op}{unary.Operand}', but reads like a mistyped '{meant}' (CWE-480). Write '{meant}' if that was meant, or '= {op}{unary.Operand}' to keep the assignment.");
            }
        }
    }
}
