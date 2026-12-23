using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>x &amp; 0</c>, <c>x | 0</c>, <c>x ^ 0</c> and <c>x &amp; -1</c>.
/// </summary>
[LydiusRule(
    "java/zero-mask",
    FindingKind.Sast,
    "Bit operation that does nothing",
    Severity.Medium,
    "x & 0, x | 0, x ^ 0 and x & -1.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9344",
    Group = "Reliability")]
public sealed class ZeroMaskRule() : JavaNodeRule("binary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Op(node) is ("&" or "|" or "^") and var op && J.Integer(node.Field("right")) is { } value && (value == 0 || value == -1 && op == "&") && J.Inner(node.Field("left")!) is { Kind: not "decimal_integer_literal" })
        {
            return At(node, op == "&" && value == 0 ? "The result is always 0." : "This changes nothing.");
        }

        return null;
    }
}
