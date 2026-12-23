using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>x === NaN</c> and similar: <c>NaN</c> is never equal to anything.
/// </summary>
[LydiusRule(
    "typescript/nan-comparison",
    FindingKind.Sast,
    "Comparison with NaN",
    Severity.High,
    "x === NaN and similar: NaN is never equal to anything.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2688",
    Group = "Reliability")]
public sealed class NanComparisonRule() : TypeScriptNodeRule("binary_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Op(node) is "===" or "==" or "!==" or "!=" or "<" or ">" or "<=" or ">=" && (IsNaN(node.Field("left")) || IsNaN(node.Field("right"))) ? At(node, "NaN equals nothing, itself included. Use Number.isNaN().") : null;

    private static bool IsNaN(TsNode? node) => node?.Text is "NaN" or "Number.NaN";
}
