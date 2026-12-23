using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Casts of an expression to the type it already has.
/// </summary>
[LydiusRule(
    "csharp/redundant-cast",
    FindingKind.Sast,
    "Redundant cast",
    Severity.Info,
    "Casts of an expression to the type it already has.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1905",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantCastRule : CSharpNodeRule<CastExpressionSyntax>
{
    protected override RuleMatch? Check(CastExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        model.GetTypeInfo(node.Expression, ct) is { Type: { TypeKind: not (TypeKind.Error or TypeKind.Dynamic) } from } && model.GetTypeInfo(node, ct).Type is { } to && SymbolEqualityComparer.IncludeNullability.Equals(from, to)
            && !model.GetConstantValue(node.Expression, ct).HasValue && Expressions.Unwrap(node.Expression) is not (ConditionalExpressionSyntax or SwitchExpressionSyntax or DefaultExpressionSyntax)
            ? At(node, $"This is a {to.ToMinimalDisplayString(model, node.SpanStart)} already. Remove the cast.")
            : null;
}
