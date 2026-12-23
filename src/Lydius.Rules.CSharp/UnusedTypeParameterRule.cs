using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Type parameters that the type or method never names (interfaces, attributes' types and empty marker types are left
/// out).
/// </summary>
[LydiusRule(
    "csharp/unused-type-parameter",
    FindingKind.Sast,
    "Unused type parameter",
    Severity.Low,
    "Type parameters that the type or method never names (interfaces, attributes' types and empty marker types are left out).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2326",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class UnusedTypeParameterRule : CSharpNodeRule<TypeParameterSyntax>
{
    protected override RuleMatch? Check(TypeParameterSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Parent?.Parent is MemberDeclarationSyntax owner and (MethodDeclarationSyntax { Body: not null } or MethodDeclarationSyntax { ExpressionBody: not null } or ClassDeclarationSyntax { Members.Count: > 0 } or StructDeclarationSyntax { Members.Count: > 0 })
            && !owner.Modifiers.Any(m => m.Kind() is SyntaxKind.OverrideKeyword or SyntaxKind.PartialKeyword or SyntaxKind.VirtualKeyword) && owner is not MethodDeclarationSyntax { ExplicitInterfaceSpecifier: not null }
            && owner.DescendantTokens().Count(t => t.IsKind(SyntaxKind.IdentifierToken) && t.ValueText == node.Identifier.ValueText) == 1
            && (owner is not MethodDeclarationSyntax method || model.GetDeclaredSymbol(method, ct) is { } symbol && !MethodSymbols.ImplementsInterface(symbol))
            ? At(node, $"Nothing uses the type parameter {node.Identifier.ValueText}. Remove it.")
            : null;
}
