using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>a =+ 1</c> and <c>a =- 1</c>, which assign plus or minus one.
/// </summary>
[LydiusRule(
    "java/reversed-operator",
    FindingKind.Sast,
    "=+ instead of +=",
    Severity.High,
    "a =+ 1 and a =- 1, which assign plus or minus one.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2757",
    Group = "Reliability")]
public sealed class ReversedOperatorRule() : JavaNodeRule("assignment_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Op(node) == "=" && node.Field("right") is { Kind: "unary_expression" } right && J.Op(right) is ("+" or "-" or "!") and var sign && node.Field("left") is { } left && node.Tree.Text[left.EndIndex..right.StartIndex].TrimStart() == "=" && node.Tree.Text[left.EndIndex..right.StartIndex].EndsWith('=') && right.Field("operand") is { } operand && operand.StartIndex > right.StartIndex + 1 ? At(node, $"This assigns the value instead of using {sign}=. Swap the two characters, or add a space.") : null;
}
