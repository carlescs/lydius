using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>!key in object</c> asks whether <c>false</c> is a key.
/// </summary>
[LydiusRule(
    "typescript/negated-left-operand",
    FindingKind.Sast,
    "! before in or instanceof",
    Severity.High,
    "!key in object asks whether false is a key.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3812",
    Group = "Reliability")]
public sealed class NegatedLeftOperandRule() : TypeScriptNodeRule("binary_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Op(node) is ("in" or "instanceof") and var op && node.Field("left") is { Kind: "unary_expression" } left && Ts.Op(left) == "!" ? At(node, $"The ! applies to the left side only. Put parentheses around the {op} expression.") : null;
}
