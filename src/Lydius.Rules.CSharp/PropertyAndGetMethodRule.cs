using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// A type with both <c>Name</c> and <c>GetName()</c>: which one is the right one?
/// </summary>
[LydiusRule(
    "csharp/property-and-get-method",
    FindingKind.Sast,
    "Property and get method for the same thing",
    Severity.Low,
    "A type with both Name and GetName(): which one is the right one?",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4059",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class PropertyAndGetMethodRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Has(SyntaxKind.PublicKeyword) && node.ParameterList.Parameters.Count == 0 && node.Arity == 0 && node.Identifier.ValueText is ['G', 'e', 't', _, ..] and var name && node.Parent is TypeDeclarationSyntax type && type.Members.OfType<PropertyDeclarationSyntax>().Any(p => p.Identifier.ValueText == name[3..] && p.Has(SyntaxKind.PublicKeyword)) ? At(node, node.Identifier, $"There is also a property {name[3..]}. Keep one, or give them names that say how they differ.") : null;
}
