using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>~~a</c> and <c>a | 0</c>, which also cut numbers above 2³¹. <c>Math.trunc</c> says it and does not.
/// </summary>
[LydiusRule(
    "typescript/bitwise-truncation",
    FindingKind.Sast,
    "Number cut with a bit operator",
    Severity.Info,
    "~~a and a | 0, which also cut numbers above 2³¹. Math.trunc says it and does not.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7767",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class BitwiseTruncationRule() : TypeScriptNodeRule("unary_expression", "binary_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Kind == "unary_expression")
        {
            return Ts.Op(node) == "~" && node.Field("argument") is { Kind: "unary_expression" } inner && Ts.Op(inner) == "~" ? At(node, "Numbers above 2³¹ come out wrong. Use Math.trunc.") : null;
        }

        return Ts.Op(node) is "|" or ">>" && node.Field("right")?.Text == "0" && node.Field("left")?.Kind != "number" ? At(node, "Numbers above 2³¹ come out wrong. Use Math.trunc.") : null;
    }
}
