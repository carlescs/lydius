using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Static fields of generic classes that do not depend on the type parameter: there is one for each <c>T</c>, not one
/// for all.
/// </summary>
[LydiusRule(
    "csharp/static-in-generic-type",
    FindingKind.Sast,
    "Static field in a generic type",
    Severity.Low,
    "Static fields of generic classes that do not depend on the type parameter: there is one for each T, not one for all.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2743",
    Group = "Reliability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class StaticInGenericTypeRule : CSharpNodeRule<FieldDeclarationSyntax>
{
    protected override RuleMatch? Check(FieldDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Has(SyntaxKind.StaticKeyword) && node.Parent is TypeDeclarationSyntax { TypeParameterList.Parameters: { Count: > 0 } parameters } && !node.DescendantTokens().Any(t => parameters.Any(p => p.Identifier.ValueText == t.ValueText))
            ? At(node, node.Declaration.Variables[0].Identifier, $"Each closed type gets its own {node.Declaration.Variables[0].Identifier.ValueText}. Move it to a class that is not generic if all should share it.")
            : null;
}
