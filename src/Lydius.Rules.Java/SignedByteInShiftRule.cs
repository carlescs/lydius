using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>(b[0] &lt;&lt; 8) + b[1]</c>: a negative byte fills the upper bits with ones.
/// </summary>
[LydiusRule(
    "java/signed-byte-in-shift",
    FindingKind.Sast,
    "Signed byte in a bit operation",
    Severity.Medium,
    "(b[0] << 8) + b[1]: a negative byte fills the upper bits with ones.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3034",
    Group = "Reliability")]
public sealed class SignedByteInShiftRule() : JavaNodeRule("binary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Op(node) is "|" or "+" && node.Field("right") is { } right && J.Inner(right) is { Kind: "array_access" } element && IsBytes(element) && node.Field("left") is { } left && J.Inner(left) is { Kind: "binary_expression" } shift && (J.Op(shift) == "<<" || J.Op(shift) is "|" or "+" && shift.Descendants("binary_expression").Any(b => J.Op(b) == "<<")) ? At(right, "A negative byte fills the upper bits with ones. Write & 0xff after it.") : null;

    private static bool IsBytes(JavaNode element) => J.TypeOf(element.Field("array")) is { Kind: "array_type" } type && type.Field("element")?.Text == "byte";
}
