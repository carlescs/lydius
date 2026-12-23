using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Overloads of a method with other members between them.
/// </summary>
[LydiusRule(
    "csharp/overloads-apart",
    FindingKind.Sast,
    "Overloads declared apart",
    Severity.Info,
    "Overloads of a method with other members between them.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4136",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class OverloadsApartRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Parent is TypeDeclarationSyntax type && node.ExplicitInterfaceSpecifier is null && type.Members.IndexOf(node) is > 1 and var index
            && !IsOverload(type.Members[index - 1], node) && type.Members.Take(index - 1).Any(m => IsOverload(m, node))
            ? At(node, node.Identifier, $"Put the overloads of {node.Identifier.ValueText} next to each other.")
            : null;

    private static bool IsOverload(MemberDeclarationSyntax member, MethodDeclarationSyntax method) =>
        member is MethodDeclarationSyntax other && other.Identifier.ValueText == method.Identifier.ValueText && other.Has(SyntaxKind.StaticKeyword) == method.Has(SyntaxKind.StaticKeyword) && Facts.IsPrivate(other) == Facts.IsPrivate(method) && other.ExplicitInterfaceSpecifier is null;
}
