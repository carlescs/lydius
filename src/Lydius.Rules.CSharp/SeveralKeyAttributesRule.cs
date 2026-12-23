using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Entities with <c>[Key]</c> on more than one property: EF Core refuses the model; a composite key needs
/// <c>[PrimaryKey]</c> or <c>HasKey</c>.
/// </summary>
[LydiusRule(
    "csharp/several-key-attributes",
    FindingKind.Sast,
    "Several [Key] attributes",
    Severity.Medium,
    "Entities with [Key] on more than one property: EF Core refuses the model; a composite key needs [PrimaryKey] or HasKey.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-8717",
    Group = "Reliability")]
public sealed class SeveralKeyAttributesRule : CSharpNodeRule<ClassDeclarationSyntax>
{
    protected override RuleMatch? Check(ClassDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Members.OfType<PropertyDeclarationSyntax>().Where(p => Facts.HasAttribute(p.AttributeLists, "Key")).Skip(1).FirstOrDefault() is { } second
            && !node.Members.OfType<PropertyDeclarationSyntax>().Any(p => p.AttributeLists.SelectMany(l => l.Attributes).Any(a => Facts.AttributeName(a) == "Column" && a.ToString().Contains("Order", StringComparison.Ordinal)))
            && !Facts.HasAttribute(node.AttributeLists, "PrimaryKey")
            ? At(second, second.Identifier, $"EF Core does not build a composite key from several [Key] attributes. Put [PrimaryKey(…)] on {node.Identifier.ValueText}.")
            : null;
}
