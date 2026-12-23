using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>==</c> between two objects whose class overrides <c>Equals</c> but not the operator: it compares references,
/// not values.
/// </summary>
[LydiusRule(
    "csharp/reference-equality",
    FindingKind.Sast,
    "References compared where Equals is overridden",
    Severity.Low,
    "== between two objects whose class overrides Equals but not the operator: it compares references, not values.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1698",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class ReferenceEqualityRule : CSharpNodeRule<BinaryExpressionSyntax>
{
    protected override RuleMatch? Check(BinaryExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Kind() is SyntaxKind.EqualsExpression or SyntaxKind.NotEqualsExpression && model.GetSymbolInfo(node, ct).Symbol is IMethodSymbol { MethodKind: MethodKind.BuiltinOperator } op
            && op.Parameters.Length == 2 && op.Parameters[0].Type.SpecialType == SpecialType.System_Object
            && Facts.TypeOf(node.Left, model, ct) is INamedTypeSymbol { TypeKind: TypeKind.Class, IsRecord: false, SpecialType: SpecialType.None } left && SymbolEqualityComparer.Default.Equals(left, Facts.TypeOf(node.Right, model, ct))
            && left.GetMembers("Equals").OfType<IMethodSymbol>().Any(m => m.IsOverride) && node.FirstAncestorOrSelf<MethodDeclarationSyntax>()?.Identifier.ValueText is not ("Equals" or "Compare")
            && node.FirstAncestorOrSelf<OperatorDeclarationSyntax>() is null
            ? At(node, $"{left.Name} overrides Equals but not ==, so this compares references. Use Equals, or ReferenceEquals if that is meant.")
            : null;
}
