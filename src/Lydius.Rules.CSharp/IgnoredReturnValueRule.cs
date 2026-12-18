using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Calls whose only effect is the value they return, used as a statement so the value is dropped (CWE-252):
/// <c>name.Trim();</c>, <c>items.Where(…);</c>, <c>list.Add(x);</c> on an <c>ImmutableList</c>, <c>date.AddDays(1);</c>. Strings,
/// LINQ, immutable collections, <c>DateTime</c>/<c>DateTimeOffset</c>/<c>TimeSpan</c>/<c>DateOnly</c>/<c>TimeOnly</c>
/// and methods marked <c>[Pure]</c> never change their receiver, so the call does nothing. Unresolved calls are not
/// reported.
/// </summary>
[LydiusRule(
    "csharp/ignored-return-value",
    FindingKind.Sast,
    "Return value ignored",
    Severity.Medium,
    "Calls to methods without side effects (string, LINQ, immutable collections, DateTime, [Pure]) whose result is dropped.",
    HelpUri = "https://cwe.mitre.org/data/definitions/252.html",
    Group = "Reliability")]
public sealed class IgnoredReturnValueRule : ICSharpRule
{
    private static readonly string[] ValueTypes =
    [
        "System.String", "System.DateTime", "System.DateTimeOffset", "System.TimeSpan", "System.DateOnly", "System.TimeOnly",
        "System.Linq.Enumerable", "System.Linq.Queryable", "System.Collections.Immutable.ImmutableArray",
        "System.Collections.Immutable.ImmutableList", "System.Collections.Immutable.ImmutableDictionary",
        "System.Collections.Immutable.ImmutableHashSet", "System.Collections.Immutable.ImmutableSortedDictionary",
        "System.Collections.Immutable.ImmutableSortedSet", "System.Collections.Immutable.ImmutableQueue",
        "System.Collections.Immutable.ImmutableStack", "System.Collections.Immutable.IImmutableList",
        "System.Collections.Immutable.IImmutableDictionary", "System.Collections.Immutable.IImmutableSet",
        "System.Collections.Frozen.FrozenDictionary", "System.Collections.Frozen.FrozenSet",
    ];

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var statement in root.DescendantNodes().OfType<ExpressionStatementSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (statement.Expression is not InvocationExpressionSyntax invocation
                || model.GetSymbolInfo(invocation, ct).Symbol is not IMethodSymbol { ReturnsVoid: false } method
                || !IsSideEffectFree(method))
            {
                continue;
            }

            yield return new RuleMatch(
                invocation,
                $"'{method.Name}' only returns a new value and changes nothing, so this call has no effect (CWE-252). Use its result (e.g. 'x = x.{method.Name}(…)') or remove the call.");
        }
    }

    private static bool IsSideEffectFree(IMethodSymbol method)
    {
        var definition = method.ReducedFrom ?? method;
        if (definition.GetAttributes().Any(a => a.AttributeClass is { Name: "PureAttribute" }))
        {
            return true;
        }

        // ImmutableArray<T>.Builder and the like do change state.
        if (definition.ContainingType is not { } type || type.ContainingType is not null && type.Name == "Builder")
        {
            return false;
        }

        // Left out: methods that write to an argument, materializing a query (which runs it, sometimes on purpose for its
        // side effects), interning, and parsing (called alone to validate, by the exception it throws).
        var typeRef = TypeRef.From(type.OriginalDefinition);
        return typeRef is not null && typeRef.Value.IsAny(ValueTypes)
            && !definition.Name.StartsWith("Parse", StringComparison.Ordinal)
            && definition.Name is not ("CopyTo" or "TryCopyTo" or "TryFormat" or "GetEnumerator" or "Intern" or "ToList" or "ToArray"
                or "ToDictionary" or "ToHashSet" or "ToLookup" or "ToImmutableArray" or "ToImmutableList" or "ToFrozenDictionary" or "ToFrozenSet");
    }
}
