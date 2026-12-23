using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Private nested classes and records nothing derives from: sealing them states it and makes calls faster.
/// </summary>
[LydiusRule(
    "csharp/private-class-not-sealed",
    FindingKind.Sast,
    "Private class that could be sealed",
    Severity.Low,
    "Private nested classes and records nothing derives from: sealing them states it and makes calls faster.",
    HelpUri = "https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca1852",
    Group = "Performance",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class PrivateClassNotSealedRule : CSharpNodeRule<TypeDeclarationSyntax>
{
    protected override RuleMatch? Check(TypeDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node is ClassDeclarationSyntax or RecordDeclarationSyntax { ClassOrStructKeyword.RawKind: not (int)SyntaxKind.StructKeyword } && node.Parent is TypeDeclarationSyntax outer && Facts.IsPrivate(node)
            && !node.Modifiers.Any(m => m.Kind() is SyntaxKind.SealedKeyword or SyntaxKind.StaticKeyword or SyntaxKind.AbstractKeyword) && !Facts.IsPartial(node)
            && !outer.DescendantNodes().OfType<BaseTypeSyntax>().Any(b => Expressions.NameOf(b.Type) == node.Identifier.ValueText)
            ? At(node, node.Identifier, $"Nothing derives from {node.Identifier.ValueText}. Make it sealed.")
            : null;
}
