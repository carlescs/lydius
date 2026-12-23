using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Classes and structs with a public <c>Equals(T)</c> for their own type that do not implement
/// <c>IEquatable&lt;T&gt;</c>: collections do not call it.
/// </summary>
[LydiusRule(
    "csharp/equals-without-iequatable",
    FindingKind.Sast,
    "Typed Equals without IEquatable",
    Severity.Low,
    "Classes and structs with a public Equals(T) for their own type that do not implement IEquatable<T>: collections do not call it.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3897",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class EqualsWithoutIequatableRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node is { Identifier.ValueText: "Equals", ParameterList.Parameters.Count: 1 } && node.Has(SyntaxKind.PublicKeyword) && !node.Has(SyntaxKind.OverrideKeyword) && !node.Has(SyntaxKind.StaticKeyword)
            && node.Parent is ClassDeclarationSyntax or StructDeclarationSyntax && model.GetDeclaredSymbol(node, ct) is { ContainingType: { } type } method && SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, type)
            && !type.AllInterfaces.Any(i => i.Name == "IEquatable")
            ? At(node, node.Identifier, $"Collections only call this through IEquatable<{type.Name}>. Implement it.")
            : null;
}
