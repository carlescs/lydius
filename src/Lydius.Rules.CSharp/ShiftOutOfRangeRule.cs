using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Shifts of an <c>int</c>, <c>uint</c>, <c>long</c> or <c>ulong</c> by a constant outside 1 to the type's width minus
/// one (CWE-1335): C# keeps only the low bits of the count, so <c>x &lt;&lt; 32</c> on an <c>int</c> is <c>x &lt;&lt; 0</c>,
/// and shifting by zero or a negative count does nothing or not what was meant. Shifts of a smaller type, which is
/// first widened to <c>int</c>, use the width of <c>int</c>.
/// </summary>
[LydiusRule(
    "csharp/shift-out-of-range",
    FindingKind.Sast,
    "Shift count out of range",
    Severity.Low,
    "Shifts by a constant of zero, a negative number, or the type's width or more, which do not shift as written.",
    HelpUri = "https://cwe.mitre.org/data/definitions/1335.html",
    Group = "Reliability")]
public sealed class ShiftOutOfRangeRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();
            var (value, count) = node switch
            {
                BinaryExpressionSyntax b when b.Kind() is SyntaxKind.LeftShiftExpression or SyntaxKind.RightShiftExpression or SyntaxKind.UnsignedRightShiftExpression => (b.Left, b.Right),
                AssignmentExpressionSyntax a when a.Kind() is SyntaxKind.LeftShiftAssignmentExpression or SyntaxKind.RightShiftAssignmentExpression or SyntaxKind.UnsignedRightShiftAssignmentExpression => (a.Left, a.Right),
                _ => default((ExpressionSyntax?, ExpressionSyntax?)),
            };
            if (value is null || count is null || Expressions.IntegerConstant(count, model, ct) is not { } shift
                || Width(model.GetTypeInfo(value, ct).ConvertedType) is not { } width
                || shift >= 1 && shift < width)
            {
                continue;
            }

            var effect = shift == 0 ? "does nothing" : $"shifts by {((shift % width) + width) % width}, as only the low bits of the count are used";
            yield return new RuleMatch(
                node,
                $"Shifting a {width}-bit value by {shift} {effect} (CWE-1335). Use a count from 1 to {width - 1}, or widen the value first.");
        }
    }

    private static int? Width(ITypeSymbol? type) => type?.SpecialType switch
    {
        SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Int16 or SpecialType.System_UInt16
            or SpecialType.System_Byte or SpecialType.System_SByte or SpecialType.System_Char => 32,
        SpecialType.System_Int64 or SpecialType.System_UInt64 => 64,
        _ => null,
    };
}
