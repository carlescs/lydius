using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Properties with a setter and no getter: code that sets one cannot check what it holds.
/// </summary>
[LydiusRule(
    "csharp/write-only-property",
    FindingKind.Sast,
    "Write-only property",
    Severity.Low,
    "Properties with a setter and no getter: code that sets one cannot check what it holds.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2376",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class WriteOnlyPropertyRule : CSharpNodeRule<PropertyDeclarationSyntax>
{
    protected override RuleMatch? Check(PropertyDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.AccessorList?.Accessors is [{ } only] && !only.IsKind(SyntaxKind.GetAccessorDeclaration) && !node.Has(SyntaxKind.OverrideKeyword) && node.ExplicitInterfaceSpecifier is null
            ? At(node, node.Identifier, $"{node.Identifier.ValueText} can be set but not read. Add a getter, or make it a Set method.")
            : null;
}
