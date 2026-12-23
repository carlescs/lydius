using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>int[,]</c>, and <c>int[][]</c> as a parameter of a public method: hard to fill in and to pass on.
/// </summary>
[LydiusRule(
    "csharp/multidimensional-array",
    FindingKind.Sast,
    "Multidimensional array",
    Severity.Info,
    "int[,], and int[][] as a parameter of a public method: hard to fill in and to pass on.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2368",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class MultidimensionalArrayRule : CSharpNodeRule<ArrayTypeSyntax>
{
    protected override RuleMatch? Check(ArrayTypeSyntax node, SemanticModel model, CancellationToken ct) =>
        node.RankSpecifiers.Any(r => r.Rank > 1) || node.RankSpecifiers.Count > 1 && node.Parent is ParameterSyntax { Parent.Parent: MethodDeclarationSyntax method } && method.Has(SyntaxKind.PublicKeyword) ? At(node, "Use a type of your own that says what the rows and columns are.") : null;
}
