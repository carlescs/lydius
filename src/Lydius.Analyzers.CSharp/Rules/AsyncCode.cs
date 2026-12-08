using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Analyzers.CSharp.Rules;

/// <summary>Helpers shared by the async rules.</summary>
internal static class AsyncCode
{
    private const string Tasks = "System.Threading.Tasks";

    /// <summary><c>Task</c>, <c>Task&lt;T&gt;</c>, <c>ValueTask</c>, <c>ValueTask&lt;T&gt;</c> (resolved types only).</summary>
    public static bool IsTask(ITypeSymbol? type) =>
        type is INamedTypeSymbol { Name: "Task" or "ValueTask" } named
        && named.ContainingNamespace?.ToDisplayString() == Tasks;

    /// <summary>A task, or a task with <c>ConfigureAwait</c> applied.</summary>
    public static bool IsAwaitable(ITypeSymbol? type) =>
        IsTask(type)
        || type is INamedTypeSymbol { Name: "ConfiguredTaskAwaitable" or "ConfiguredValueTaskAwaitable" } configured
        && configured.ContainingNamespace?.ToDisplayString() == "System.Runtime.CompilerServices";

    /// <summary>The method, local function, accessor, lambda or anonymous method the node is in.</summary>
    public static SyntaxNode? EnclosingFunction(SyntaxNode node) =>
        node.Ancestors().FirstOrDefault(a => a is BaseMethodDeclarationSyntax or LocalFunctionStatementSyntax
            or AccessorDeclarationSyntax or AnonymousFunctionExpressionSyntax);

    /// <summary>Whether the node runs in an <c>async</c> function, so it could <c>await</c> instead of blocking.</summary>
    public static bool InAsyncFunction(SyntaxNode node) => EnclosingFunction(node) switch
    {
        BaseMethodDeclarationSyntax method => method.Modifiers.Any(SyntaxKind.AsyncKeyword),
        LocalFunctionStatementSyntax local => local.Modifiers.Any(SyntaxKind.AsyncKeyword),
        AnonymousFunctionExpressionSyntax lambda => lambda.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword),
        _ => false,
    };
}
