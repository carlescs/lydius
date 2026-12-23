using System.Globalization;
using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Comparisons of a sum or product with a decimal fraction: <c>0.1 + 0.2 === 0.3</c> is false.
/// </summary>
[LydiusRule(
    "typescript/float-equality",
    FindingKind.Sast,
    "Decimals compared with ===",
    Severity.Low,
    "Comparisons of a sum or product with a decimal fraction: 0.1 + 0.2 === 0.3 is false.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1244",
    Group = "Reliability")]
public sealed class FloatEqualityRule() : TypeScriptNodeRule("binary_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Op(node) is "===" or "==" or "!==" or "!=" && node.Field("left") is { } left && node.Field("right") is { } right && (IsFraction(left) && IsComputed(right) || IsFraction(right) && IsComputed(left))
            ? At(node, "Decimals are rounded, so this is rarely exact. Compare the difference with a small tolerance.")
            : null;

    private static bool IsFraction(TsNode node) => node.Kind == "number" && double.TryParse(node.Text, CultureInfo.InvariantCulture, out var value) && value * 1024 % 1 != 0;

    private static bool IsComputed(TsNode node) => Ts.Inner(node) is { Kind: "binary_expression" } sum && Ts.Op(sum) is "+" or "-" or "*" or "/";
}
