using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// x =+ 1, x =- 1 and x =! y, which assign instead of adding, subtracting or comparing.
/// </summary>
[LydiusRule(
    "go/reversed-operator",
    FindingKind.Sast,
    "Operator written backwards",
    Severity.High,
    "x =+ 1, x =- 1 and x =! y, which assign instead of adding, subtracting or comparing.",
    HelpUri = "https://cwe.mitre.org/data/definitions/480.html",
    Group = "Reliability")]
public sealed class ReversedOperatorRule() : GoNodeRule("assignment_statement")
{
    protected override GoRuleMatch? Check(GoNode node) =>
        G.Op(node) == "=" && node.Children.FirstOrDefault(c => c.Kind == "=") is { } equals && G.Items(node.Field("right")) is [{ Kind: "unary_expression" } value] && G.Op(value) is "+" or "-" or "!" && value.StartIndex == equals.EndIndex
            && value.Field("operand") is { } operand && operand.StartIndex > value.StartIndex + 1 ? At(node, $"This assigns {value.Text}. Write {G.Op(value)}= if that is meant, or put a space after the =.") : null;
}
