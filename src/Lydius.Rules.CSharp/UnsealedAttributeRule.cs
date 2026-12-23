using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Attribute classes that are neither <c>sealed</c> nor <c>abstract</c>: looking them up also searches for derived
/// ones.
/// </summary>
[LydiusRule(
    "csharp/unsealed-attribute",
    FindingKind.Sast,
    "Attribute class not sealed",
    Severity.Info,
    "Attribute classes that are neither sealed nor abstract: looking them up also searches for derived ones.",
    HelpUri = "https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca1813",
    Group = "Performance",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class UnsealedAttributeRule : CSharpNodeRule<ClassDeclarationSyntax>
{
    protected override RuleMatch? Check(ClassDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        !node.Modifiers.Any(m => m.Kind() is SyntaxKind.SealedKeyword or SyntaxKind.AbstractKeyword) && Facts.IsOrDerives(model.GetDeclaredSymbol(node, ct)?.BaseType, "System.Attribute")
            ? At(node, node.Identifier, $"Seal {node.Identifier.ValueText}, so finding it is faster.")
            : null;
}
