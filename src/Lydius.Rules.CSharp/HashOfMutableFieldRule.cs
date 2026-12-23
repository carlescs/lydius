using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// An object in a dictionary or <c>HashSet</c> cannot be found any more after the field changes.
/// </summary>
[LydiusRule(
    "csharp/hash-of-mutable-field",
    FindingKind.Sast,
    "GetHashCode that uses a field that changes",
    Severity.Low,
    "An object in a dictionary or HashSet cannot be found any more after the field changes.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2328",
    Group = "Reliability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class HashOfMutableFieldRule : CSharpNodeRule<IdentifierNameSyntax>
{
    protected override RuleMatch? Check(IdentifierNameSyntax node, SemanticModel model, CancellationToken ct) =>
        node.FirstAncestorOrSelf<MethodDeclarationSyntax>() is { Identifier.ValueText: "GetHashCode", ParameterList.Parameters.Count: 0 } method && method.Has(SyntaxKind.OverrideKeyword) && model.GetSymbolInfo(node, ct).Symbol is IFieldSymbol { IsReadOnly: false, IsConst: false, IsStatic: false } field && SymbolEqualityComparer.Default.Equals(field.ContainingType, (model.GetDeclaredSymbol(method, ct) as IMethodSymbol)?.ContainingType) ? At(node, $"After {field.Name} changes, sets and dictionaries do not find the object. Make it readonly.") : null;
}
