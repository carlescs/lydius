using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// The compiler copies a <c>public const</c> into the programs that use it: they keep the old value until they are
/// built again.
/// </summary>
[LydiusRule(
    "csharp/public-constant",
    FindingKind.Sast,
    "Public constant",
    Severity.Info,
    "The compiler copies a public const into the programs that use it: they keep the old value until they are built again.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2339",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class PublicConstantRule : CSharpNodeRule<FieldDeclarationSyntax>
{
    protected override RuleMatch? Check(FieldDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Has(SyntaxKind.ConstKeyword) && node.Has(SyntaxKind.PublicKeyword) && node.Ancestors().OfType<BaseTypeDeclarationSyntax>().All(t => t.Has(SyntaxKind.PublicKeyword)) ? At(node, "Programs that use it keep the old value until they are built again. Use static readonly, or a property.") : null;
}
