using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Synchronous calls inside an <c>async</c> function when an <c>*Async</c> counterpart with compatible parameters
/// and an awaitable return type exists on the same type (like .NET's CA1849). Calling the synchronous method holds
/// a thread while waiting, which hurts scalability and can starve the thread pool.
/// <para>
/// Only reported inside <c>async</c> functions (outside <c>lock</c> statements, where <c>await</c> is illegal).
/// In-memory streams/readers (<c>MemoryStream</c>, <c>StringReader</c>, <c>StringWriter</c>), <c>Dispose</c>,
/// <c>CancellationTokenSource.Cancel</c>, and EF Core <c>Add</c>/<c>AddRange</c> are excluded.
/// </para>
/// </summary>
[LydiusRule(
    "csharp/prefer-async",
    FindingKind.Sast,
    "Prefer async method",
    Severity.Low,
    "Synchronous calls inside an async function when a compatible *Async counterpart exists on the same type.",
    HelpUri = "https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca1849",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class PreferAsyncRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();

            if (!AsyncCode.InAsyncFunction(invocation) || InLockStatement(invocation))
            {
                continue;
            }

            if (model.GetSymbolInfo(invocation, ct).Symbol is not IMethodSymbol method
                || method.MethodKind != MethodKind.Ordinary
                || IsExcluded(method))
            {
                continue;
            }

            if (FindAsyncCounterpart(method, invocation.SpanStart, model) is { } asyncCounterpart)
            {
                yield return new RuleMatch(
                    invocation,
                    $"'{method.Name}' blocks in an async function where '{asyncCounterpart.Name}' is available. Await '{asyncCounterpart.Name}' instead so the thread is not held while waiting.");
            }
        }
    }

    private static bool InLockStatement(SyntaxNode node)
    {
        var function = AsyncCode.EnclosingFunction(node);
        for (var current = node.Parent; current is not null && current != function; current = current.Parent)
        {
            if (current.Parent is LockStatementSyntax lockStmt && lockStmt.Statement == current)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsExcluded(IMethodSymbol method)
    {
        if (method.Name.EndsWith("Async", StringComparison.Ordinal)
            || AsyncCode.IsAwaitable(method.ReturnType)
            || IsAsyncEnumerable(method.ReturnType)
            || AsyncCode.IsTask(method.ContainingType))
        {
            return true;
        }

        if (method.Name == "Dispose")
        {
            return true;
        }

        if (TypeRef.From(method.ContainingType) is not { } containingType)
        {
            return false;
        }

        if (containingType.IsAny(["System.IO.MemoryStream", "System.IO.StringReader", "System.IO.StringWriter"]))
        {
            return true;
        }

        if (method.Name == "Cancel" && containingType.Is("System.Threading.CancellationTokenSource"))
        {
            return true;
        }

        // EF Core's AddAsync/AddRangeAsync are only for HiLo value generators; docs recommend the sync Add/AddRange.
        if (method.Name is "Add" or "AddRange"
            && method.ContainingType.ContainingNamespace?.ToDisplayString() is { } ns
            && ns.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal))
        {
            return true;
        }

        return false;
    }

    private static bool IsAsyncEnumerable(ITypeSymbol? type) =>
        type is INamedTypeSymbol { Name: "IAsyncEnumerable" } named
        && named.ContainingNamespace?.ToDisplayString() == "System.Collections.Generic";

    private static IMethodSymbol? FindAsyncCounterpart(IMethodSymbol method, int position, SemanticModel model)
    {
        var asyncName = method.Name + "Async";

        for (var type = method.ContainingType; type is not null && type.SpecialType != SpecialType.System_Object; type = type.BaseType)
        {
            foreach (var candidate in type.GetMembers(asyncName).OfType<IMethodSymbol>())
            {
                if (IsCompatibleAsync(method, candidate, position, model))
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    private static bool IsCompatibleAsync(IMethodSymbol sync, IMethodSymbol candidate, int position, SemanticModel model)
    {
        if (candidate.IsStatic != sync.IsStatic
            || candidate.Arity != sync.Arity
            || !model.IsAccessible(position, candidate))
        {
            return false;
        }

        var effectiveCandidate = sync.Arity > 0 ? candidate.Construct([.. sync.TypeArguments]) : candidate;

        if (!HasCompatibleReturnType(sync, effectiveCandidate.ReturnType))
        {
            return false;
        }

        return HasCompatibleParameters(sync.Parameters, effectiveCandidate.Parameters);
    }

    private static bool HasCompatibleReturnType(IMethodSymbol sync, ITypeSymbol candidateReturn)
    {
        if (!AsyncCode.IsTask(candidateReturn) || candidateReturn is not INamedTypeSymbol namedReturn)
        {
            return false;
        }

        if (sync.ReturnsVoid)
        {
            return namedReturn.TypeArguments.Length == 0;
        }

        return namedReturn.TypeArguments.Length == 1
            && SymbolEqualityComparer.Default.Equals(namedReturn.TypeArguments[0], sync.ReturnType);
    }

    private static bool HasCompatibleParameters(
        System.Collections.Immutable.ImmutableArray<IParameterSymbol> syncParams,
        System.Collections.Immutable.ImmutableArray<IParameterSymbol> asyncParams)
    {
        if (asyncParams.Length != syncParams.Length
            && !(asyncParams.Length == syncParams.Length + 1 && IsCancellationToken(asyncParams[^1].Type)))
        {
            return false;
        }

        for (var i = 0; i < syncParams.Length; i++)
        {
            if (syncParams[i].RefKind != asyncParams[i].RefKind
                || !SymbolEqualityComparer.Default.Equals(syncParams[i].Type, asyncParams[i].Type))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsCancellationToken(ITypeSymbol type) =>
        type is INamedTypeSymbol { Name: "CancellationToken" } named
        && named.ContainingNamespace?.ToDisplayString() == "System.Threading";
}
