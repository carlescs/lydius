using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>Small syntax helpers shared by the rules that compare or inspect expressions.</summary>
internal static class Expressions
{
    /// <summary>The expression without the parentheses around it.</summary>
    public static ExpressionSyntax Unwrap(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax parenthesized)
        {
            expression = parenthesized.Expression;
        }

        return expression;
    }

    /// <summary>Whether two expressions are written the same way, ignoring parentheses, whitespace and comments.</summary>
    public static bool AreSame(SyntaxNode left, SyntaxNode right) =>
        left is ExpressionSyntax l && right is ExpressionSyntax r
            ? SyntaxFactory.AreEquivalent(Unwrap(l), Unwrap(r), topLevel: false)
            : SyntaxFactory.AreEquivalent(left, right, topLevel: false);

    /// <summary>
    /// Whether evaluating the expression twice gives the same value without changing anything: no calls, assignments,
    /// increments, object creations or awaits (property reads are taken as free of side effects).
    /// </summary>
    public static bool IsSideEffectFree(SyntaxNode expression) =>
        !expression.DescendantNodesAndSelf().Any(n => n is InvocationExpressionSyntax
            or AssignmentExpressionSyntax
            or BaseObjectCreationExpressionSyntax
            or ArrayCreationExpressionSyntax
            or ImplicitArrayCreationExpressionSyntax
            or AwaitExpressionSyntax
            or AnonymousFunctionExpressionSyntax
            || n.IsKind(SyntaxKind.PreIncrementExpression)
            || n.IsKind(SyntaxKind.PreDecrementExpression)
            || n.IsKind(SyntaxKind.PostIncrementExpression)
            || n.IsKind(SyntaxKind.PostDecrementExpression));

    /// <summary>The written name of a member access, identifier or generic name, else null.</summary>
    public static string? NameOf(ExpressionSyntax expression) => Unwrap(expression) switch
    {
        IdentifierNameSyntax id => id.Identifier.ValueText,
        GenericNameSyntax generic => generic.Identifier.ValueText,
        MemberAccessExpressionSyntax member => member.Name.Identifier.ValueText,
        MemberBindingExpressionSyntax binding => binding.Name.Identifier.ValueText,
        QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
        AliasQualifiedNameSyntax alias => alias.Name.Identifier.ValueText,
        _ => null,
    };

    /// <summary>Whether the node is inside a lambda, anonymous method or local function below <paramref name="boundary"/>.</summary>
    public static bool IsInNestedFunction(SyntaxNode node, SyntaxNode boundary)
    {
        for (var current = node.Parent; current is not null && current != boundary; current = current.Parent)
        {
            if (current is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether the type is <c>float</c>, <c>double</c> or <c>Half</c> (or, unresolved, written so).</summary>
    public static bool IsFloatingPoint(ITypeSymbol? type) =>
        type?.SpecialType is SpecialType.System_Single or SpecialType.System_Double
        || type is { Name: "Half", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } };

    /// <summary>The integer value of a compile-time constant expression, if it has one.</summary>
    public static long? IntegerConstant(ExpressionSyntax expression, SemanticModel model, CancellationToken ct) =>
        model.GetConstantValue(expression, ct) is { HasValue: true, Value: var value }
            ? value switch
            {
                int i => i,
                long l => l,
                short s => s,
                sbyte sb => sb,
                byte b => b,
                ushort us => us,
                uint ui => ui,
                ulong ul when ul <= long.MaxValue => (long)ul,
                _ => null,
            }
            : null;
}
