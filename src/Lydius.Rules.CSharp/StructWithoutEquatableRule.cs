using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Public structs that do not implement <c>IEquatable&lt;T&gt;</c>: <c>Equals</c> and dictionaries then compare them
/// by reflection.
/// </summary>
[LydiusRule(
    "csharp/struct-without-equatable",
    FindingKind.Sast,
    "Struct without IEquatable",
    Severity.Info,
    "Public structs that do not implement IEquatable<T>: Equals and dictionaries then compare them by reflection.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3898",
    Group = "Performance",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class StructWithoutEquatableRule : CSharpNodeRule<StructDeclarationSyntax>
{
    protected override RuleMatch? Check(StructDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Has(SyntaxKind.PublicKeyword) && !node.Has(SyntaxKind.RefKeyword) && !Facts.IsPartial(node) && node.Members.Any(m => m is FieldDeclarationSyntax or PropertyDeclarationSyntax && !m.Has(SyntaxKind.StaticKeyword) && !m.Has(SyntaxKind.ConstKeyword)) && node.BaseList?.Types.Any(t => t.Type.ToString().Contains("IEquatable<", StringComparison.Ordinal)) != true ? At(node, node.Identifier, "It is compared by reflection. Implement IEquatable<T>, or make it a record struct.") : null;
}
