using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>(x &amp; 1) == 2</c>: the mask has already removed the bits.
/// </summary>
[LydiusRule(
    "java/incompatible-mask",
    FindingKind.Sast,
    "Bit mask comparison that never holds",
    Severity.Medium,
    "(x & 1) == 2: the mask has already removed the bits.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-7438",
    Group = "Reliability")]
public sealed class IncompatibleMaskRule() : JavaNodeRule("binary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Op(node) is "==" or "!=" && J.Integer(node.Field("right")) is { } value && node.Field("left") is { } left && J.Inner(left) is { Kind: "binary_expression" } masked && J.Integer(masked.Field("right")) is { } mask && (J.Op(masked) == "&" && (value & ~mask) != 0 || J.Op(masked) == "|" && (mask & ~value) != 0))
        {
            return At(node, $"The mask makes this always {(J.Op(node) == "==" ? "false" : "true")}.");
        }

        return null;
    }
}
