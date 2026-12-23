using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>!!flag</c>, <c>- -a</c> and <c>~~bits</c>, which cancel out.
/// </summary>
[LydiusRule(
    "java/repeated-prefix-operator",
    FindingKind.Sast,
    "Operator written twice",
    Severity.Medium,
    "!!flag, - -a and ~~bits, which cancel out.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2761",
    Group = "Reliability")]
public sealed class RepeatedPrefixOperatorRule() : JavaNodeRule("unary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Op(node) is { } op && node.Field("operand") is { Kind: "unary_expression" } inner && J.Op(inner) == op && op != "+" ? At(node, "The two cancel out. Remove both, or one of them.") : null;
}
