using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>a &gt; b ? a : b</c>, where <c>Math.max(a, b)</c> says it.
/// </summary>
[LydiusRule(
    "typescript/ternary-as-min-max",
    FindingKind.Sast,
    "Smaller or larger of two with a condition",
    Severity.Info,
    "a > b ? a : b, where Math.max(a, b) says it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7766",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class TernaryAsMinMaxRule() : TypeScriptNodeRule("ternary_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Field("condition") is { } condition && Ts.Inner(condition) is { Kind: "binary_expression" } compare && Ts.Op(compare) is (">" or "<" or ">=" or "<=") and var op && compare.Field("left") is { } left && compare.Field("right") is { } right && node.Field("consequence") is { } yes && node.Field("alternative") is { } no && Ts.IsPure(left) && Ts.IsPure(right) && left.Kind != "string" && right.Kind != "string" && (Ts.Same(left, yes) && Ts.Same(right, no) || Ts.Same(left, no) && Ts.Same(right, yes)))
        {
            return At(node, $"Write Math.{(op[0] == '>' == Ts.Same(left, yes) ? "max" : "min")}({left.Text}, {right.Text}).");
        }

        return null;
    }
}
