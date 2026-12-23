using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Public fields of classes that are neither <c>const</c> nor <c>readonly</c>: the class cannot check or notice
/// changes. Structs, attributes' and interop types' fields are left out.
/// </summary>
[LydiusRule(
    "csharp/public-field",
    FindingKind.Sast,
    "Public instance field",
    Severity.Low,
    "Public fields of classes that are neither const nor readonly: the class cannot check or notice changes. Structs, attributes' and interop types' fields are left out.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1104",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class PublicFieldRule : CSharpNodeRule<FieldDeclarationSyntax>
{
    protected override RuleMatch? Check(FieldDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Parent is ClassDeclarationSyntax type && node.Has(SyntaxKind.PublicKeyword) && node.AttributeLists.Count == 0 && type.AttributeLists.Count == 0
            && !node.Modifiers.Any(m => m.Kind() is SyntaxKind.ConstKeyword or SyntaxKind.StaticKeyword or SyntaxKind.ReadOnlyKeyword)
            ? At(node, node.Declaration.Variables[0].Identifier, $"Any code can change {node.Declaration.Variables[0].Identifier.ValueText}. Make it a property.")
            : null;
}
