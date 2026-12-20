using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// An integer division stored as, passed as or returned as a <c>float</c>, <c>double</c> or <c>decimal</c>
/// (<c>double ratio = done / total;</c>): the division runs on integers and drops the fraction before the conversion
/// (CWE-682). Cast one operand first (<c>(double)done / total</c>). Divisions whose result is converted by an explicit
/// cast are left out, as the cast says the truncation is wanted.
/// </summary>
[LydiusRule(
    "csharp/integer-division-to-float",
    FindingKind.Sast,
    "Integer division converted to floating point",
    Severity.Low,
    "Integer divisions converted to float, double or decimal, which lose the fraction before the conversion.",
    HelpUri = "https://cwe.mitre.org/data/definitions/682.html",
    Group = "Reliability")]
public sealed class IntegerDivisionToFloatRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var division in root.DescendantNodes().OfType<BinaryExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (!division.IsKind(SyntaxKind.DivideExpression) || division.Parent is CastExpressionSyntax)
            {
                continue;
            }

            var info = model.GetTypeInfo(division, ct);
            if (IsInteger(info.Type) && info.ConvertedType?.SpecialType is SpecialType.System_Single or SpecialType.System_Double or SpecialType.System_Decimal)
            {
                yield return new RuleMatch(
                    division,
                    $"'{division}' divides integers, so the fraction is dropped before the result becomes a {info.ConvertedType.ToDisplayString()} (CWE-682). Cast an operand first, e.g. '({info.ConvertedType.ToDisplayString()}){division.Left} / {division.Right}'.");
            }
        }
    }

    private static bool IsInteger(ITypeSymbol? type) => type?.SpecialType is SpecialType.System_Int32 or SpecialType.System_UInt32
        or SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_Int16 or SpecialType.System_UInt16
        or SpecialType.System_Byte or SpecialType.System_SByte;
}
