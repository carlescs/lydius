using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Analyzers.CSharp.Rules;

/// <summary>
/// A property or field set with <c>=</c>: <c>settings.DtdProcessing = …</c>, or <c>DtdProcessing = …</c>
/// in an object initializer. Gives the member's name and the types it may belong to, also when the type
/// is unresolved (see <see cref="TypeRef"/>).
/// </summary>
internal sealed record MemberAssignment(string Name, IReadOnlyList<TypeRef> OwnerTypes, ExpressionSyntax Value, AssignmentExpressionSyntax Node)
{
    public bool IsOn(string fullTypeName) => OwnerTypes.Any(t => t.Is(fullTypeName));

    /// <summary>The receiver as written (<c>psi</c> in <c>psi.Arguments = …</c>), or the object creation for initializers.</summary>
    public SyntaxNode? Receiver => Node.Left switch
    {
        MemberAccessExpressionSyntax m => m.Expression,
        _ => Node.Parent is InitializerExpressionSyntax { Parent: BaseObjectCreationExpressionSyntax creation } ? creation : null,
    };

    public static MemberAssignment? Of(SyntaxNode node, SemanticModel model, CancellationToken ct)
    {
        if (node is not AssignmentExpressionSyntax assignment || !assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)
            || NameOf(assignment.Left) is not { } name)
        {
            return null;
        }

        // In an initializer the left side is a bare name; elsewhere it needs a receiver, or it is this class's own member.
        var inInitializer = assignment.Parent is InitializerExpressionSyntax { Parent: BaseObjectCreationExpressionSyntax };
        if (assignment.Left is IdentifierNameSyntax && !inInitializer)
        {
            return null;
        }

        var symbol = model.GetSymbolInfo(assignment.Left, ct).Symbol;
        IReadOnlyList<TypeRef> owners;
        if (symbol is IPropertySymbol or IFieldSymbol && symbol.ContainingType is { TypeKind: not TypeKind.Error } containing)
        {
            owners = [.. TypeRef.SelfAndBases(containing)];
        }
        else
        {
            // Unresolved: the created type, or the receiver's type (or its written name).
            ITypeSymbol? type = null;
            ExpressionSyntax? written = null;
            if (assignment.Left is MemberAccessExpressionSyntax access)
            {
                type = model.GetTypeInfo(access.Expression, ct).Type;
                written = access.Expression;
            }
            else if (assignment.Parent?.Parent is BaseObjectCreationExpressionSyntax creation)
            {
                type = model.GetTypeInfo(creation, ct).Type;
                written = (creation as ObjectCreationExpressionSyntax)?.Type;
            }

            owners = TypeRef.From(type) is not null ? [.. TypeRef.SelfAndBases(type)]
                : written is not null && TypeRef.FromSyntax(written) is { } byName ? [byName]
                : [];
        }

        return new MemberAssignment(name, owners, assignment.Right, assignment);
    }

    public static string? NameOf(ExpressionSyntax expression) => expression switch
    {
        IdentifierNameSyntax id => id.Identifier.ValueText,
        MemberAccessExpressionSyntax m => m.Name.Identifier.ValueText,
        MemberBindingExpressionSyntax b => b.Name.Identifier.ValueText,
        _ => null,
    };

    /// <summary>Whether <paramref name="expression"/> is the enum member <c>Type.Member</c> (<c>DtdProcessing.Parse</c>).</summary>
    public static bool IsEnumMember(ExpressionSyntax expression, string fullTypeName, string member, SemanticModel model, CancellationToken ct)
    {
        while (expression is ParenthesizedExpressionSyntax p)
        {
            expression = p.Expression;
        }

        if (expression is not MemberAccessExpressionSyntax access || access.Name.Identifier.ValueText != member)
        {
            return false;
        }

        var owner = model.GetSymbolInfo(access, ct).Symbol?.ContainingType is { TypeKind: not TypeKind.Error } containing
            ? TypeRef.From(containing)
            : TypeRef.FromSyntax(access.Expression);
        return owner is { } t && t.Is(fullTypeName);
    }

    public static bool IsFalse(ExpressionSyntax expression, SemanticModel model, CancellationToken ct) =>
        model.GetConstantValue(expression, ct) is { HasValue: true, Value: false } || expression.IsKind(SyntaxKind.FalseLiteralExpression);
}
