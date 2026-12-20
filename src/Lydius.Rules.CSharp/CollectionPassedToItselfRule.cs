using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// A collection passed to one of its own methods (<c>list.AddRange(list)</c>, <c>set.UnionWith(set)</c>,
/// <c>list.Equals(list)</c>): the call does nothing useful, or changes the collection while enumerating it, which
/// throws (CWE-1041). Usually another collection was meant.
/// </summary>
[LydiusRule(
    "csharp/collection-passed-to-itself",
    FindingKind.Sast,
    "Collection passed to itself",
    Severity.Medium,
    "Collections passed to their own AddRange, UnionWith, ExceptWith and similar methods.",
    HelpUri = "https://cwe.mitre.org/data/definitions/1041.html",
    Group = "Reliability")]
public sealed class CollectionPassedToItselfRule : ICSharpRule
{
    private static readonly HashSet<string> Methods =
    [
        "AddRange", "InsertRange", "UnionWith", "ExceptWith", "IntersectWith", "SymmetricExceptWith", "IsSubsetOf",
        "IsSupersetOf", "IsProperSubsetOf", "IsProperSupersetOf", "Overlaps", "SetEquals", "Union", "Except", "Intersect",
        "SequenceEqual", "Contains", "Remove", "Add", "Equals",
    ];

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (invocation is not { Expression: MemberAccessExpressionSyntax access, ArgumentList.Arguments: [var argument] }
                || !Methods.Contains(access.Name.Identifier.ValueText)
                || !Expressions.AreSame(access.Expression, argument.Expression)
                || !Expressions.IsSideEffectFree(access.Expression)
                || !IsCollection(model.GetTypeInfo(access.Expression, ct).Type))
            {
                continue;
            }

            yield return new RuleMatch(
                invocation,
                $"'{access.Expression}' is passed to its own '{access.Name.Identifier.ValueText}', which does nothing useful or changes the collection while reading it (CWE-1041). Check which collection was meant.");
        }
    }

    private static bool IsCollection(ITypeSymbol? type) =>
        type is not null && type.SpecialType != SpecialType.System_String
        && (type is IArrayTypeSymbol || type.AllInterfaces.Any(i => i.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T));
}
