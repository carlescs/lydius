using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Overrides whose parameters are named differently than in the base method: named arguments work through one type
/// and not the other.
/// </summary>
[LydiusRule(
    "csharp/parameter-renamed-in-override",
    FindingKind.Sast,
    "Override with other parameter names",
    Severity.Low,
    "Overrides whose parameters are named differently than in the base method: named arguments work through one type and not the other.",
    HelpUri = "https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca1725",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ParameterRenamedInOverrideRule : CSharpNodeRule<ParameterSyntax>
{
    protected override RuleMatch? Check(ParameterSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Parent?.Parent is MethodDeclarationSyntax method && method.Has(SyntaxKind.OverrideKeyword) && node.Parent is ParameterListSyntax list && model.GetDeclaredSymbol(method, ct)?.OverriddenMethod is { } parent
            && parent.Parameters.ElementAtOrDefault(list.Parameters.IndexOf(node)) is { Name: { Length: > 0 } name } inherited && name != node.Identifier.ValueText && inherited.Type is not ITypeParameterSymbol
            && parent.OriginalDefinition.Parameters[inherited.Ordinal].Type is not ITypeParameterSymbol && !node.Identifier.ValueText.StartsWith('_') && parent.ContainingType.SpecialType != SpecialType.System_Object
            ? At(node, node.Identifier, $"The base method calls this {name}. Use the same name, so named arguments and documentation match.")
            : null;
}
