using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Conditional (<c>?:</c>) expressions nested inside another conditional expression, including chained
/// <c>a ? x : b ? y : z</c> expressions. Nesting ternaries makes control flow hard to follow; extracting a
/// local variable, using <c>if</c>/<c>else</c>, or using a <c>switch</c> expression keeps each branch clear.
/// <para>
/// Ternaries inside a nested lambda, anonymous method, local function or LINQ query body belong to that
/// callable's own scope and are not treated as nested inside an enclosing ternary.
/// </para>
/// </summary>
[LydiusRule(
    "csharp/nested-ternary",
    FindingKind.Sast,
    "Nested ternary",
    Severity.Low,
    "Conditional (?:) expressions nested inside another conditional expression, including chained ternaries.",
    HelpUri = "https://en.wikipedia.org/wiki/Ternary_conditional_operator",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class NestedTernaryRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var ternary in root.DescendantNodes().OfType<ConditionalExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (HasEnclosingTernary(ternary))
            {
                yield return new RuleMatch(
                    ternary,
                    "Nested ternary expression reduces readability. Extract the inner condition into a local variable, if/else statement or switch expression.");
            }
        }
    }

    private static bool HasEnclosingTernary(ConditionalExpressionSyntax ternary)
    {
        for (var current = ternary.Parent; current is not null; current = current.Parent)
        {
            if (current is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax or MemberDeclarationSyntax or QueryBodySyntax)
            {
                return false;
            }

            if (current is ConditionalExpressionSyntax)
            {
                return true;
            }
        }

        return false;
    }
}
