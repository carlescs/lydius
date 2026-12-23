using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>sealed</c> on a member of a sealed class.
/// </summary>
[LydiusRule(
    "csharp/redundant-modifier",
    FindingKind.Sast,
    "Modifier that changes nothing",
    Severity.Info,
    "sealed on a member of a sealed class.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2333",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantModifierRule : CSharpNodeRule<MemberDeclarationSyntax>
{
    protected override RuleMatch? Check(MemberDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node is MethodDeclarationSyntax or PropertyDeclarationSyntax or EventDeclarationSyntax or IndexerDeclarationSyntax && node.Has(SyntaxKind.SealedKeyword) && (node.Parent is ClassDeclarationSyntax type && type.Has(SyntaxKind.SealedKeyword) || node.Parent is StructDeclarationSyntax) ? At(node, node.Modifiers.First(m => m.IsKind(SyntaxKind.SealedKeyword)), "Nobody can derive from this type anyway. Remove sealed.") : null;
}
