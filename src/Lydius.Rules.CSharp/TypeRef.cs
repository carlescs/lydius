using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// A type as the rules see it: namespace and name when Roslyn resolved it, only the written name when
/// it did not (a NuGet package that was not restored, or source-only mode). Unresolved types match by
/// name alone, so rules still work, with less precision.
/// </summary>
internal readonly record struct TypeRef(string? Namespace, string Name)
{
    public bool IsResolved => Namespace is not null;

    public bool Is(string fullName)
    {
        var dot = fullName.LastIndexOf('.');
        var (ns, name) = (fullName[..dot], fullName[(dot + 1)..]);
        return Name == name && (!IsResolved || Namespace == ns);
    }

    public bool IsAny(IEnumerable<string> fullNames) => fullNames.Any(Is);

    public static TypeRef? From(ITypeSymbol? type) => type switch
    {
        null => null,
        { TypeKind: TypeKind.Error, Name.Length: 0 } => null, // e.g. a type in an unknown namespace
        { TypeKind: TypeKind.Error } => new TypeRef(null, type.Name),
        _ => new TypeRef(type.ContainingNamespace?.ToDisplayString() ?? string.Empty, type.Name),
    };

    /// <summary>The type and its base types (and, for resolved types, its interfaces).</summary>
    public static IEnumerable<TypeRef> SelfAndBases(ITypeSymbol? type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (From(current) is { } typeRef)
            {
                yield return typeRef;
            }
        }

        if (type is null)
        {
            yield break;
        }

        foreach (var @interface in type.AllInterfaces)
        {
            yield return From(@interface)!.Value;
        }
    }

    /// <summary>
    /// The types of an expression: <paramref name="type"/> and its bases when it resolved, else the type name
    /// <paramref name="written"/> spells (see <see cref="FromSyntax"/>), else none.
    /// </summary>
    public static IReadOnlyList<TypeRef> ResolvedOrWritten(ITypeSymbol? type, ExpressionSyntax? written) =>
        From(type) is not null ? [.. SelfAndBases(type)] : Written(written);

    private static IReadOnlyList<TypeRef> Written(ExpressionSyntax? written) =>
        written is not null && FromSyntax(written) is { } byName ? [byName] : [];

    /// <summary>The written type name of an expression such as <c>MD5</c> in <c>MD5.Create()</c>, when nothing resolved.</summary>
    public static TypeRef? FromSyntax(ExpressionSyntax expression) => expression switch
    {
        IdentifierNameSyntax id => new TypeRef(null, id.Identifier.ValueText),
        QualifiedNameSyntax q => new TypeRef(null, q.Right.Identifier.ValueText),
        MemberAccessExpressionSyntax m => new TypeRef(null, m.Name.Identifier.ValueText),
        AliasQualifiedNameSyntax a => new TypeRef(null, a.Name.Identifier.ValueText),
        _ => null,
    };
}

/// <summary>A called method: its type (see <see cref="TypeRef"/>), name and, when resolved, the symbol.</summary>
internal sealed record CallTarget(TypeRef? ContainingType, IEnumerable<TypeRef> ReceiverTypes, string Name, IMethodSymbol? Symbol)
{
    public static CallTarget? Of(InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken ct)
    {
        var info = model.GetSymbolInfo(invocation, ct);
        var method = info.Symbol as IMethodSymbol ?? info.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault();

        ExpressionSyntax? receiver = invocation.Expression switch
        {
            MemberAccessExpressionSyntax m => m.Expression,
            MemberBindingExpressionSyntax => null,
            _ => null,
        };
        var name = invocation.Expression switch
        {
            MemberAccessExpressionSyntax m => m.Name.Identifier.ValueText,
            MemberBindingExpressionSyntax b => b.Name.Identifier.ValueText,
            IdentifierNameSyntax id => id.Identifier.ValueText,
            GenericNameSyntax g => g.Identifier.ValueText,
            _ => null,
        };
        if (name is null)
        {
            return null;
        }

        var receiverType = receiver is null ? null : model.GetTypeInfo(receiver, ct).Type;
        var receiverTypes = TypeRef.ResolvedOrWritten(receiverType, receiver);

        if (method is not null)
        {
            var definition = method.ReducedFrom ?? method;
            return new CallTarget(TypeRef.From(definition.ContainingType), receiverTypes, method.Name, method);
        }

        // Unresolved: a static call names its type (MD5.Create); an instance call has the receiver's type.
        var containing = receiverType is { TypeKind: not TypeKind.Error } ? TypeRef.From(receiverType) : Unresolved(receiver, receiverType);
        return new CallTarget(containing, receiverTypes, name, null);
    }

    private static TypeRef? Unresolved(ExpressionSyntax? receiver, ITypeSymbol? receiverType) =>
        receiver is null ? null : TypeRef.From(receiverType) ?? TypeRef.FromSyntax(receiver);

    /// <summary>The argument passed for parameter <paramref name="parameterName"/> (by name or position), or the one at <paramref name="fallbackIndex"/>.</summary>
    public ArgumentSyntax? Argument(ArgumentListSyntax? arguments, string parameterName, int fallbackIndex) =>
        FindArgument(arguments, Symbol, parameterName, fallbackIndex);

    internal static ArgumentSyntax? FindArgument(ArgumentListSyntax? arguments, IMethodSymbol? method, string parameterName, int fallbackIndex)
    {
        if (arguments is null)
        {
            return null;
        }

        var named = arguments.Arguments.FirstOrDefault(a => a.NameColon?.Name.Identifier.ValueText == parameterName);
        if (named is not null)
        {
            return named;
        }

        var index = method?.Parameters.IndexOf(method.Parameters.FirstOrDefault(p => p.Name == parameterName)!) ?? -1;
        if (index < 0)
        {
            index = fallbackIndex;
        }

        return index >= 0 && index < arguments.Arguments.Count && arguments.Arguments[index].NameColon is null
            ? arguments.Arguments[index]
            : null;
    }
}
