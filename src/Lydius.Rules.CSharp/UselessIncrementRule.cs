using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Increments and decrements whose result is thrown away (CWE-563): <c>i = i++</c> stores the old value back, so
/// <c>i</c> never changes, and <c>return i++</c> on a local or by-value parameter returns the old value and drops the
/// new one.
/// </summary>
[LydiusRule(
    "csharp/useless-increment",
    FindingKind.Sast,
    "Useless increment",
    Severity.Medium,
    "i = i++ and return i++ on a local, where the increment is lost.",
    HelpUri = "https://cwe.mitre.org/data/definitions/563.html",
    Group = "Reliability")]
public sealed class UselessIncrementRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var postfix in root.DescendantNodes().OfType<PostfixUnaryExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (postfix.Kind() is not (SyntaxKind.PostIncrementExpression or SyntaxKind.PostDecrementExpression))
            {
                continue;
            }

            var parent = postfix.Parent;
            while (parent is ParenthesizedExpressionSyntax)
            {
                parent = parent.Parent;
            }

            var lost = parent switch
            {
                AssignmentExpressionSyntax assignment when assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)
                    && Expressions.AreSame(assignment.Left, postfix.Operand) => true,
                ReturnStatementSyntax or ArrowExpressionClauseSyntax => IsLocal(postfix.Operand, model, ct),
                _ => false,
            };
            if (lost)
            {
                yield return new RuleMatch(
                    postfix,
                    $"The new value of '{postfix.Operand}' from '{postfix.OperatorToken.ValueText}' is never used: the old value is {(parent is AssignmentExpressionSyntax ? "stored back" : "returned")} and the change is lost (CWE-563). Use '{postfix.Operand} {postfix.OperatorToken.ValueText[0]}= 1', the prefix form, or drop the operator.");
            }
        }
    }

    /// <summary>A by-value local or parameter of the function that returns it (a captured one lives on in the closure).</summary>
    private static bool IsLocal(ExpressionSyntax operand, SemanticModel model, CancellationToken ct)
    {
        var symbol = model.GetSymbolInfo(operand, ct).Symbol;
        if (symbol is not (ILocalSymbol { IsRef: false } or IParameterSymbol { RefKind: RefKind.None }))
        {
            return false;
        }

        var declaration = symbol.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(ct);
        return declaration is not null && Function(declaration) == Function(operand);
    }

    private static SyntaxNode? Function(SyntaxNode node) =>
        node.AncestorsAndSelf().FirstOrDefault(n => n is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax or BaseMethodDeclarationSyntax
            or AccessorDeclarationSyntax or PropertyDeclarationSyntax or IndexerDeclarationSyntax);
}
