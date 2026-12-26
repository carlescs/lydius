using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Comparisons with true and false, and !true.
/// </summary>
[LydiusRule(
    "go/redundant-boolean-literal",
    FindingKind.Sast,
    "Redundant boolean literal",
    Severity.Info,
    "Comparisons with true and false, and !true.",
    HelpUri = "https://go.dev/doc/effective_go#if",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantBooleanLiteralRule() : GoNodeRule("binary_expression", "unary_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        if (node.Kind == "unary_expression")
        {
            return G.Op(node) == "!" && node.Field("operand") is { Kind: "true" or "false" } ? At(node, "Write the other literal.") : null;
        }

        return OtherSide(node) is { } other && (G.Op(node) is "&&" or "||" || G.Op(node) is "==" or "!=" && !MayBeInterface(other))
            ? At(node, "The literal adds nothing. Use the other side, with ! if needed.") : null;
    }

    /// <summary>What a <c>true</c> or <c>false</c> is combined with; null when neither side is one.</summary>
    private static GoNode? OtherSide(GoNode node) => (node.Field("left"), node.Field("right")) switch
    {
        ({ Kind: "true" or "false" }, var right) => right,
        (var left, { Kind: "true" or "false" }) => left,
        _ => null,
    };

    /// <summary><c>data["admin"] == true</c> also asks whether an <c>any</c> holds a bool, so the file must show that the variable is one.</summary>
    private static bool MayBeInterface(GoNode value)
    {
        value = G.Inner(value);
        return value.Kind == "index_expression" || value.Kind == "identifier" && G.TypeOf(value) != "bool" && !G.Values(value).Any(v => v.Kind is "true" or "false" or "unary_expression" or "binary_expression");
    }
}
