using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>object[] a = new string[1]</c>: <c>a[0] = 1</c> then throws an <c>ArrayTypeMismatchException</c>.
/// </summary>
[LydiusRule(
    "csharp/array-covariance",
    FindingKind.Sast,
    "Array kept as an array of a base type",
    Severity.Low,
    "object[] a = new string[1]: a[0] = 1 then throws an ArrayTypeMismatchException.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2330",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class ArrayCovarianceRule : CSharpNodeRule<ExpressionSyntax>
{
    protected override RuleMatch? Check(ExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node is ArrayCreationExpressionSyntax or ImplicitArrayCreationExpressionSyntax && model.GetTypeInfo(node, ct) is { Type: IArrayTypeSymbol made, ConvertedType: IArrayTypeSymbol kept } && !SymbolEqualityComparer.Default.Equals(made.ElementType, kept.ElementType) && made.ElementType.IsReferenceType && kept.ElementType.TypeKind != TypeKind.Error && made.ElementType.TypeKind != TypeKind.Error && node.Parent is EqualsValueClauseSyntax or AssignmentExpressionSyntax ? At(node, $"Writing another {kept.ElementType.Name} into it throws. Use an array of {kept.ElementType.Name}, or IReadOnlyList.") : null;
}
