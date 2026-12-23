using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Private methods that use no instance member of their class.
/// </summary>
[LydiusRule(
    "csharp/could-be-static",
    FindingKind.Sast,
    "Private method that could be static",
    Severity.Low,
    "Private methods that use no instance member of their class.",
    HelpUri = "https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca1822",
    Group = "Performance",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class CouldBeStaticRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.IsPrivate(node) && !node.Has(SyntaxKind.StaticKeyword) && node.AttributeLists.Count == 0 && node.ExplicitInterfaceSpecifier is null && ((SyntaxNode?)node.Body ?? node.ExpressionBody) is { } body
            && !node.Has(SyntaxKind.PartialKeyword) && node.Parent is ClassDeclarationSyntax or StructDeclarationSyntax or RecordDeclarationSyntax
            && !body.DescendantNodes().Any(n => n is ThisExpressionSyntax or BaseExpressionSyntax || n is SimpleNameSyntax name && UsesInstance(name, model, ct))
            ? At(node, node.Identifier, $"{node.Identifier.ValueText} uses no instance member. Make it static.")
            : null;

    private static bool UsesInstance(SimpleNameSyntax name, SemanticModel model, CancellationToken ct) =>
        !(name.Parent is MemberAccessExpressionSyntax access && access.Name == name || name.Parent is MemberBindingExpressionSyntax)
        && (model.GetSymbolInfo(name, ct).Symbol switch
        {
            null => true,
            { IsStatic: true } or INamespaceOrTypeSymbol => false,
            IFieldSymbol or IPropertySymbol or IMethodSymbol { MethodKind: not MethodKind.LocalFunction } or IEventSymbol => true,
            _ => false,
        });
}
