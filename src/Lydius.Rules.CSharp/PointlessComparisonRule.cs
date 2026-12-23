using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Unsigned numbers and chars compared with zero or less (<c>count &gt;= 0</c>, <c>size &lt; 0</c>): the result never
/// changes.
/// </summary>
[LydiusRule(
    "csharp/pointless-comparison",
    FindingKind.Sast,
    "Comparison that is always true or false",
    Severity.Medium,
    "Unsigned numbers and chars compared with zero or less (count >= 0, size < 0): the result never changes.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2198",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class PointlessComparisonRule : CSharpNodeRule<BinaryExpressionSyntax>
{
    protected override RuleMatch? Check(BinaryExpressionSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node.Kind() is SyntaxKind.GreaterThanOrEqualExpression or SyntaxKind.LessThanExpression && Expressions.IntegerConstant(node.Right, model, ct) == 0
            && !model.GetConstantValue(node.Left, ct).HasValue && Facts.TypeOf(node.Left, model, ct)?.SpecialType is SpecialType.System_Byte or SpecialType.System_UInt16 or SpecialType.System_UInt32 or SpecialType.System_UInt64 or SpecialType.System_Char)
        {
            return At(node, $"{node.Left} is never negative, so this is always {(node.IsKind(SyntaxKind.LessThanExpression) ? "false" : "true")}.");
        }

        return null;
    }
}
