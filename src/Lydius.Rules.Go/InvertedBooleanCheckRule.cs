using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// !(a == b), which a != b says directly. !(a &lt; b) is left out: with NaN it is not a &gt;= b.
/// </summary>
[LydiusRule(
    "go/inverted-boolean-check",
    FindingKind.Sast,
    "Inverted comparison",
    Severity.Info,
    "!(a == b), which a != b says directly.",
    HelpUri = "https://go.dev/doc/effective_go#if",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class InvertedBooleanCheckRule() : GoNodeRule("unary_expression")
{
    protected override GoRuleMatch? Check(GoNode node)
    {
        if (G.Op(node) != "!" || node.Field("operand") is not { Kind: "parenthesized_expression" } operand || G.Inner(operand) is not { Kind: "binary_expression" } comparison)
        {
            return null;
        }

        return G.Op(comparison) switch
        {
            "==" => At(node, "Write != instead."),
            "!=" => At(node, "Write == instead."),
            _ => null,
        };
    }
}
