using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Comparisons and calculations with the same expression on both sides.
/// </summary>
[LydiusRule(
    "go/identical-operands",
    FindingKind.Sast,
    "Same expression on both sides",
    Severity.Medium,
    "Comparisons and calculations with the same expression on both sides.",
    HelpUri = "https://cwe.mitre.org/data/definitions/570.html",
    Group = "Reliability")]
public sealed class IdenticalOperandsRule() : GoNodeRule("binary_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node) =>
        G.Op(node) is not ("+" or "*" or "<<") && node.Field("left") is { } left && G.Same(left, node.Field("right")) && !G.IsLiteral(G.Inner(left)) && G.IsPure(left)
            && !(G.Op(node) is "-" or "/" && G.TypeOf(left) is null or "float32" or "float64") && !(G.Op(node) is "!=" or "==" && G.Inner(left).Kind is "identifier" or "index_expression" or "selector_expression" && !IsWhole(left)) ? At(node, "Both sides are the same. One of them is a mistake.") : null;

    /// <summary>x != x and x - x == 0 ask whether a number is NaN, so it counts only when the file shows that x is something else.</summary>
    private static bool IsWhole(GoNode value) => G.TypeOf(value) is "string" or "int" or "int8" or "int16" or "int32" or "int64" or "uint" or "uint8" or "uint16" or "uint32" or "uint64" or "byte" or "rune" or "bool" or "error"
        || G.Values(G.Inner(value)).Any(v => GoSyntaxTree.StringValue(v) is not null || v.Kind == "int_literal");
}
