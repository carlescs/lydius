using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>x % 2 == 1</c> is false for negative odd numbers.
/// </summary>
[LydiusRule(
    "java/modulus-equality",
    FindingKind.Sast,
    "Remainder compared with 1",
    Severity.Medium,
    "x % 2 == 1 is false for negative odd numbers.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2197",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class ModulusEqualityRule() : JavaNodeRule("binary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Op(node) is "==" or "!=" && J.Integer(node.Field("right")) is { } value && value != 0 && J.Inner(node.Field("left")!) is { Kind: "binary_expression" } remainder && J.Op(remainder) == "%" && J.Primitive(remainder.Field("left")) is "int" or "long" && remainder.Field("left") is { Kind: "identifier" } name && J.VariableOf(name) is { IsParameter: true } ? At(node, "The remainder of a negative number is negative. Use != 0, or Math.floorMod.") : null;
}
