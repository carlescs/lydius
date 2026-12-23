using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Static fields other code can change: <c>public static</c> fields that are not <c>readonly</c>, and <c>readonly</c>
/// ones that hold an array or a mutable collection.
/// </summary>
[LydiusRule(
    "csharp/mutable-public-field",
    FindingKind.Sast,
    "Mutable static state exposed",
    Severity.Low,
    "Static fields other code can change: public static fields that are not readonly, and readonly ones that hold an array or a mutable collection.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2386",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class MutablePublicFieldRule : CSharpNodeRule<FieldDeclarationSyntax>
{
    protected override RuleMatch? Check(FieldDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (!node.Has(SyntaxKind.StaticKeyword) || !node.Modifiers.Any(m => m.Kind() is SyntaxKind.PublicKeyword or SyntaxKind.InternalKeyword or SyntaxKind.ProtectedKeyword)
            || node.Has(SyntaxKind.ConstKeyword) || Facts.HasAttribute(node.AttributeLists, "ThreadStatic"))
        {
            return null;
        }

        var variable = node.Declaration.Variables[0];
        if (!node.Has(SyntaxKind.ReadOnlyKeyword))
        {
            return node.Has(SyntaxKind.PublicKeyword) ? At(node, variable.Identifier, $"Any code can replace {variable.Identifier.ValueText}. Make it readonly or const, or wrap it in a property.") : null;
        }

        return node.Has(SyntaxKind.PublicKeyword) && model.GetTypeInfo(node.Declaration.Type, ct).Type is { } type && IsMutable(type) && !IsEmpty(variable.Initializer?.Value)
            ? At(node, variable.Identifier, $"readonly protects the field, not its elements: any code can change what {variable.Identifier.ValueText} holds. Expose an immutable or read-only collection.")
            : null;
    }

    private static bool IsMutable(ITypeSymbol type) =>
        type.TypeKind == TypeKind.Array || type is { TypeKind: TypeKind.Class, ContainingNamespace: { } ns } && ns.ToDisplayString() == "System.Collections.Generic";

    private static bool IsEmpty(ExpressionSyntax? value) =>
        value is null or CollectionExpressionSyntax { Elements.Count: 0 } or InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Empty" } };
}
