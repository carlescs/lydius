using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Unsealed classes that implement <c>IEquatable&lt;T&gt;</c> for themselves: <c>a.Equals(b)</c> and
/// <c>b.Equals(a)</c> can differ for a derived class.
/// </summary>
[LydiusRule(
    "csharp/unsealed-equatable",
    FindingKind.Sast,
    "IEquatable on a class that can be derived from",
    Severity.Low,
    "Unsealed classes that implement IEquatable<T> for themselves: a.Equals(b) and b.Equals(a) can differ for a derived class.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4035",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class UnsealedEquatableRule : CSharpNodeRule<ClassDeclarationSyntax>
{
    protected override RuleMatch? Check(ClassDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        !node.Modifiers.Any(m => m.Kind() is SyntaxKind.SealedKeyword or SyntaxKind.AbstractKeyword) && node.BaseList?.Types.SelectMany(t => t.Type.DescendantNodesAndSelf()).OfType<GenericNameSyntax>().Any(g => g.Identifier.ValueText == "IEquatable" && g.TypeArgumentList.Arguments[0].ToString() == node.Identifier.ValueText) == true
            ? At(node, node.Identifier, $"Seal {node.Identifier.ValueText}, or a derived class can equal its base but not the other way round.")
            : null;
}
