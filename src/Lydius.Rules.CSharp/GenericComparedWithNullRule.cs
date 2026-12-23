using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>T value</c> where <c>T</c> can be a number: <c>value == null</c> is then never true.
/// </summary>
[LydiusRule(
    "csharp/generic-compared-with-null",
    FindingKind.Sast,
    "Value of an open type compared with null",
    Severity.Low,
    "T value where T can be a number: value == null is then never true.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2955",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class GenericComparedWithNullRule : CSharpNodeRule<BinaryExpressionSyntax>
{
    protected override RuleMatch? Check(BinaryExpressionSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node.IsKind(SyntaxKind.EqualsExpression) || node.IsKind(SyntaxKind.NotEqualsExpression))
        {
            return node.Right.IsKind(SyntaxKind.NullLiteralExpression) && (model.GetSymbolInfo(node.Left, ct).Symbol switch { IParameterSymbol p => p.Type, ILocalSymbol l => l.Type, IFieldSymbol f => f.Type, IPropertySymbol p => p.Type, _ => null }) is ITypeParameterSymbol { HasReferenceTypeConstraint: false, NullableAnnotation: not NullableAnnotation.Annotated } type && !type.ConstraintTypes.Any(t => t.TypeKind == TypeKind.Class) ? At(node, $"This is never true when {type.Name} is a number. Compare with default, or add where {type.Name} : class.") : null;
        }

        return null;
    }
}
