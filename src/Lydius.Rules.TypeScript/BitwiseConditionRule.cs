using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>&amp;</c> or <c>|</c> between comparisons, where <c>&amp;&amp;</c> or <c>||</c> was meant.
/// </summary>
[LydiusRule(
    "typescript/bitwise-condition",
    FindingKind.Sast,
    "Bitwise operator between conditions",
    Severity.Medium,
    "& or | between comparisons, where && or || was meant.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1529",
    Group = "Reliability")]
public sealed class BitwiseConditionRule() : TypeScriptNodeRule("binary_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Op(node) is ("&" or "|") and var op && node.Field("left") is { } left && node.Field("right") is { } right && (IsCondition(left) || IsCondition(right))
            ? At(node, $"This works on bits and always evaluates both sides. Write {op}{op}.")
            : null;

    private static bool IsCondition(TsNode node) => Ts.Inner(node) is { Kind: "binary_expression" } inner && Ts.Op(inner) is "===" or "!==" or "==" or "!=" or "<" or ">" or "<=" or ">=" or "&&" or "||";
}
