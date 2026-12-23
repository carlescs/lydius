using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Operators with the same expression left and right, such as <c>a === a</c> or <c>a &amp;&amp; a</c> (<c>x !==
/// x</c>, a test for <c>NaN</c>, has its own rule).
/// </summary>
[LydiusRule(
    "typescript/identical-operands",
    FindingKind.Sast,
    "Same expression on both sides",
    Severity.Medium,
    "Operators with the same expression left and right, such as a === a or a && a (x !== x, a test for NaN, has its own rule).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1764",
    Group = "Reliability")]
public sealed class IdenticalOperandsRule() : TypeScriptNodeRule("binary_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Op(node) is not (null or "+" or "*" or "<<" or "**") && node.Field("left") is { } left && Ts.Same(left, node.Field("right")) && Ts.IsPure(left) && !Ts.IsLiteral(left)
            && !(Ts.Op(node) is "!==" or "===" or "!=" or "==" && left.Kind is "identifier" or "member_expression")
            || Ts.Op(node) is "===" or "==" && node.Field("left") is { Kind: "identifier" or "member_expression" } same && Ts.Same(same, node.Field("right")) && node.Parent is not { Kind: "unary_expression" } && !Ts.IsInTest(node)
            ? At(node, "Both sides are the same. One of them was meant to be something else.")
            : null;
}
