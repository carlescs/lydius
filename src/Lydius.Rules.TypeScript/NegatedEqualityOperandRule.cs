using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>!a === b</c> compares <c>false</c> or <c>true</c> with <c>b</c>; <c>a !== b</c> was meant.
/// </summary>
[LydiusRule(
    "typescript/negated-equality-operand",
    FindingKind.Sast,
    "! on the left of a comparison",
    Severity.High,
    "!a === b compares false or true with b; a !== b was meant.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7736",
    Group = "Reliability")]
public sealed class NegatedEqualityOperandRule() : TypeScriptNodeRule("binary_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Op(node) is "===" or "==" or "!==" or "!=" && node.Field("left") is { Kind: "unary_expression" } left && Ts.Op(left) == "!" && left.Field("argument") is not { Kind: "unary_expression" }
            && node.Field("right") is { Kind: not ("true" or "false" or "unary_expression") } right && right.Kind is "string" or "number" or "null" or "undefined" or "identifier" or "member_expression" && (right.Kind is not ("identifier" or "member_expression") || left.Field("argument")!.Kind is "identifier" or "member_expression" && Ts.Op(node) is "===" or "==" && !right.Text.StartsWith("is", StringComparison.Ordinal))
            ? At(node, "The ! applies to the left side only. Use the other operator.")
            : null;
}
