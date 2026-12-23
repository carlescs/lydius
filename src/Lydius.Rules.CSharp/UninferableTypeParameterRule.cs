using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Generic methods whose type parameter is in none of the parameters: <c>Get&lt;User&gt;()</c>.
/// </summary>
[LydiusRule(
    "csharp/uninferable-type-parameter",
    FindingKind.Sast,
    "Type parameter that callers must write",
    Severity.Info,
    "Generic methods whose type parameter is in none of the parameters: Get<User>().",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4018",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class UninferableTypeParameterRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.TypeParameterList is { } list && node.Has(SyntaxKind.PublicKeyword) && !node.Has(SyntaxKind.OverrideKeyword) && node.ParameterList.Parameters.Count > 0 && list.Parameters.FirstOrDefault(t => !node.ParameterList.DescendantNodes().OfType<IdentifierNameSyntax>().Any(i => i.Identifier.ValueText == t.Identifier.ValueText)) is { } missing ? At(missing, $"Callers must write {missing.Identifier.ValueText} each time. Take a parameter that says it.") : null;
}
