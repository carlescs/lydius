using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Assignments of a variable, field or property to itself (<c>x = x</c>, <c>this.name = name</c> is fine, <c>name = name</c>
/// is not): nothing changes, and it usually stands where a parameter was meant to be stored (CWE-480). Object
/// initializers (<c>new C { X = X }</c>, where the sides name different things) are left out.
/// </summary>
[LydiusRule(
    "csharp/self-assignment",
    FindingKind.Sast,
    "Self-assignment",
    Severity.Medium,
    "Variables, fields and properties assigned to themselves, which changes nothing.",
    HelpUri = "https://cwe.mitre.org/data/definitions/480.html",
    Group = "Reliability")]
public sealed class SelfAssignmentRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var assignment in root.DescendantNodes().OfType<AssignmentExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)
                && assignment.Parent is not InitializerExpressionSyntax and not AnonymousObjectMemberDeclaratorSyntax
                && (Expressions.AreSame(assignment.Left, assignment.Right) || SameMemberOfThis(assignment, model, ct))
                && Expressions.IsSideEffectFree(assignment.Left))
            {
                yield return new RuleMatch(
                    assignment,
                    $"'{assignment.Left}' is assigned to itself, which changes nothing (CWE-480). If a parameter or another value was meant, assign that (use 'this.' when a parameter hides a field).");
            }
        }
    }

    /// <summary><c>this.X = X</c>: the same field or property of this object, written two ways.</summary>
    private static bool SameMemberOfThis(AssignmentExpressionSyntax assignment, SemanticModel model, CancellationToken ct)
    {
        static bool OnThis(ExpressionSyntax e) =>
            Expressions.Unwrap(e) is IdentifierNameSyntax or MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax };

        return OnThis(assignment.Left) && OnThis(assignment.Right)
            && model.GetSymbolInfo(assignment.Left, ct).Symbol is IFieldSymbol or IPropertySymbol
            && SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(assignment.Left, ct).Symbol, model.GetSymbolInfo(assignment.Right, ct).Symbol);
    }
}
