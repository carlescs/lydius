using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Indexers that take something else than a number, a text, an <c>Index</c>, a <c>Range</c>, a <c>Guid</c>, an enum
/// or a type parameter.
/// </summary>
[LydiusRule(
    "csharp/unusual-indexer",
    FindingKind.Sast,
    "Indexer with an unusual type",
    Severity.Info,
    "Indexers that take something else than a number, a text, an Index, a Range, a Guid, an enum or a type parameter.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3876",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class UnusualIndexerRule : CSharpNodeRule<IndexerDeclarationSyntax>
{
    protected override RuleMatch? Check(IndexerDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.ParameterList.Parameters is [{ Type: { } type }] && !node.Has(SyntaxKind.OverrideKeyword) && node.ExplicitInterfaceSpecifier is null && model.GetTypeInfo(type, ct).Type is { TypeKind: TypeKind.Class or TypeKind.Struct or TypeKind.Interface, SpecialType: SpecialType.None or SpecialType.System_Object or SpecialType.System_Boolean or SpecialType.System_Double } key && key.Name is not ("Index" or "Range" or "Guid" or "Type") ? At(type, "Readers expect a position or a key here. Use a method.") : null;
}
