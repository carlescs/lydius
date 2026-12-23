using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>!(a == b)</c>, which <c>a != b</c> says.
/// </summary>
[LydiusRule(
    "java/inverted-boolean-check",
    FindingKind.Sast,
    "Comparison turned around with !",
    Severity.Info,
    "!(a == b), which a != b says.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1940",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class InvertedBooleanCheckRule() : JavaNodeRule("unary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Op(node) == "!" && node.Field("operand") is { Kind: "parenthesized_expression" } operand && J.Inner(operand) is { Kind: "binary_expression" } inner && J.Op(inner) is ("==" or "!=" or "<" or ">" or "<=" or ">=") and var op && (op is "==" or "!=" || J.Primitive(inner.Field("left")) is "int" or "long") ? At(node, "Turn the operator around instead.") : null;
}
