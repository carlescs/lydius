using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>==</c> and <c>!=</c> between <c>float</c>, <c>double</c> or <c>Half</c> values (CWE-1077): rounding makes values
/// that should be equal differ in the last bits (<c>0.1 + 0.2 != 0.3</c>), so compare with a tolerance. Comparisons
/// with a constant zero or infinity (exact values, often guards before a division) are left out, and so are
/// <c>x != x</c> NaN tests and comparisons with <c>NaN</c> (see <c>csharp/nan-comparison</c>).
/// </summary>
[LydiusRule(
    "csharp/float-equality",
    FindingKind.Sast,
    "Floating-point equality",
    Severity.Low,
    "== and != between floating-point values, which rounding makes unreliable.",
    HelpUri = "https://cwe.mitre.org/data/definitions/1077.html",
    Group = "Reliability")]
public sealed class FloatEqualityRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var binary in root.DescendantNodes().OfType<BinaryExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (binary.Kind() is not (SyntaxKind.EqualsExpression or SyntaxKind.NotEqualsExpression)
                || !Expressions.IsFloatingPoint(model.GetTypeInfo(binary.Left, ct).ConvertedType)
                || !Expressions.IsFloatingPoint(model.GetTypeInfo(binary.Right, ct).ConvertedType)
                || Expressions.AreSame(binary.Left, binary.Right)
                || IsExact(binary.Left, model, ct) || IsExact(binary.Right, model, ct))
            {
                continue;
            }

            yield return new RuleMatch(
                binary,
                $"'{binary.OperatorToken.ValueText}' on floating-point values is unreliable: rounding makes values that should be equal differ in the last bits (CWE-1077). Compare the difference with a tolerance, e.g. Math.Abs(a - b) < 1e-9.");
        }
    }

    /// <summary>Zero, infinities and NaN, which compare exactly (NaN has its own rule).</summary>
    private static bool IsExact(ExpressionSyntax expression, SemanticModel model, CancellationToken ct)
    {
        if (model.GetConstantValue(expression, ct) is { HasValue: true, Value: var value })
        {
            var d = Convert.ToDouble(value, System.Globalization.CultureInfo.InvariantCulture);
            return d == 0 || double.IsInfinity(d) || double.IsNaN(d);
        }

        return Expressions.NameOf(expression) is "NaN" or "PositiveInfinity" or "NegativeInfinity" or "Zero";
    }
}
