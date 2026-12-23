using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>x &lt;&lt; 32</c> for an <c>int</c> and <c>x &gt;&gt; 64</c> for a <c>long</c>, which do nothing.
/// </summary>
[LydiusRule(
    "java/useless-shift",
    FindingKind.Sast,
    "Shift by zero or by too many bits",
    Severity.Medium,
    "x << 32 for an int and x >> 64 for a long, which do nothing.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2183",
    Group = "Reliability")]
public sealed class UselessShiftRule() : JavaNodeRule("binary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Op(node) is "<<" or ">>" or ">>>" && J.Integer(node.Field("right")) is { } bits && (bits == 0 && node.Parent is not { Kind: "binary_expression" or "parenthesized_expression" or "array_initializer" or "cast_expression" } && node.Field("left") is { } shifted && !J.IsNumber(shifted) || bits > 31 && J.Primitive(node.Field("left")) is "int" or "short" or "byte" or "char" || bits > 63 && J.Primitive(node.Field("left")) == "long"))
        {
            return At(node, bits == 0 ? "Shifting by 0 does nothing." : "Only the last bits of the count are used, so this shifts by less. Cast to long first.");
        }

        return null;
    }
}
