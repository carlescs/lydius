using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Private fields assigned only where they are declared or in a constructor (structs, partial types and
/// <c>volatile</c> fields are left out).
/// </summary>
[LydiusRule(
    "csharp/field-could-be-readonly",
    FindingKind.Sast,
    "Field that could be readonly",
    Severity.Low,
    "Private fields assigned only where they are declared or in a constructor (structs, partial types and volatile fields are left out).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2933",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class FieldCouldBeReadonlyRule : CSharpNodeRule<FieldDeclarationSyntax>
{
    protected override RuleMatch? Check(FieldDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (!Facts.IsPrivate(node) || node.Parent is not TypeDeclarationSyntax type || Facts.IsPartial(type) || node.AttributeLists.Count > 0 || node.Declaration.Variables is not [var variable]
            || node.Modifiers.Any(m => m.Kind() is SyntaxKind.ReadOnlyKeyword or SyntaxKind.ConstKeyword or SyntaxKind.VolatileKeyword or SyntaxKind.FixedKeyword)
            || model.GetTypeInfo(node.Declaration.Type, ct).Type is not { TypeKind: not TypeKind.Error } fieldType || fieldType is { IsValueType: true, SpecialType: SpecialType.None, IsReadOnly: false, TypeKind: not TypeKind.Enum })
        {
            return null;
        }

        var name = variable.Identifier.ValueText;
        var written = type.DescendantNodes().OfType<IdentifierNameSyntax>().Where(i => i.Identifier.ValueText == name && (Facts.IsWritten(i) || i.Parent is MemberAccessExpressionSyntax { Expression: not ThisExpressionSyntax } other && other.Name == i && Facts.IsWritten(other))).ToList();
        var isStatic = node.Has(SyntaxKind.StaticKeyword);
        return (written.Count > 0 || variable.Initializer is not null) && written.All(w =>
                w.Ancestors().FirstOrDefault(a => a is MemberDeclarationSyntax or AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax) is ConstructorDeclarationSyntax constructor
                && constructor.Parent == type && constructor.Has(SyntaxKind.StaticKeyword) == isStatic)
            ? At(node, variable.Identifier, $"{name} never changes after construction. Make it readonly.")
            : null;
    }
}
