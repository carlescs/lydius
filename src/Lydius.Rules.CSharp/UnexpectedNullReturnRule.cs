using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>return null</c> where callers never expect it (CWE-476): from a method that returns <c>Task</c>,
/// <c>Task&lt;T&gt;</c>, <c>ValueTask</c> or <c>ValueTask&lt;T&gt;</c> without being <c>async</c> (awaiting the null task
/// throws a <c>NullReferenceException</c>; return <c>Task.CompletedTask</c> or <c>Task.FromResult</c>), and from a
/// <c>ToString()</c> override (return an empty string). Lambdas and local functions are checked as well.
/// </summary>
[LydiusRule(
    "csharp/unexpected-null-return",
    FindingKind.Sast,
    "Null task or string returned",
    Severity.Medium,
    "return null from non-async Task methods and from ToString overrides, which callers do not expect.",
    HelpUri = "https://cwe.mitre.org/data/definitions/476.html",
    Group = "Reliability")]
public sealed class UnexpectedNullReturnRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();
            var (returned, function) = node switch
            {
                ReturnStatementSyntax { Expression: { } expression } => (expression, Function(node)),
                ArrowExpressionClauseSyntax arrow => (arrow.Expression, Function(node)),
                LambdaExpressionSyntax { ExpressionBody: { } body } lambda => (body, lambda),
                _ => default((ExpressionSyntax?, SyntaxNode?)),
            };
            if (returned is null || function is null || !IsNull(returned, model, ct))
            {
                continue;
            }

            var symbol = function is AnonymousFunctionExpressionSyntax ? model.GetSymbolInfo(function, ct).Symbol : model.GetDeclaredSymbol(function, ct);
            if (symbol is IMethodSymbol method && Problem(method) is { } message)
            {
                yield return new RuleMatch(returned, message);
            }
        }
    }

    /// <summary>Why null is wrong for this method's callers, or null when it is fine.</summary>
    private static string? Problem(IMethodSymbol method)
    {
        if (!method.IsAsync && AsyncCode.IsAwaitable(method.ReturnType) && method.ReturnType.Name is "Task" or "ValueTask")
        {
            var instead = method.ReturnType is INamedTypeSymbol { IsGenericType: true } ? "Task.FromResult(…)" : "Task.CompletedTask";
            return $"Awaiting the null this returns throws a NullReferenceException, as callers expect a task from a method returning {method.ReturnType.Name} (CWE-476). Return {instead} instead.";
        }

        return method is { Name: "ToString", IsOverride: true, Parameters.Length: 0 }
            ? "ToString() should never return null: string formatting, logging and debuggers call it and expect a string (CWE-476). Return an empty string instead."
            : null;
    }

    private static bool IsNull(ExpressionSyntax expression, SemanticModel model, CancellationToken ct)
    {
        var value = Expressions.Unwrap(expression);
        while (value is PostfixUnaryExpressionSyntax suppressed && suppressed.IsKind(SyntaxKind.SuppressNullableWarningExpression))
        {
            value = Expressions.Unwrap(suppressed.Operand);
        }

        return value.IsKind(SyntaxKind.NullLiteralExpression)
            || value.IsKind(SyntaxKind.DefaultLiteralExpression) && model.GetTypeInfo(expression, ct).ConvertedType is { IsReferenceType: true };
    }

    private static SyntaxNode? Function(SyntaxNode node) =>
        node.Ancestors().FirstOrDefault(a => a is MethodDeclarationSyntax or LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax
            or AccessorDeclarationSyntax or PropertyDeclarationSyntax or OperatorDeclarationSyntax or ConversionOperatorDeclarationSyntax);
}
