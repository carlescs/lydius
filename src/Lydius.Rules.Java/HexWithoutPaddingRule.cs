using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Integer.toHexString(b &amp; 0xff)</c>: a byte under 16 gives one digit.
/// </summary>
[LydiusRule(
    "java/hex-without-padding",
    FindingKind.Sast,
    "Hash written without leading zeros",
    Severity.Medium,
    "Integer.toHexString(b & 0xff): a byte under 16 gives one digit.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4425",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class HexWithoutPaddingRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "toHexString" && J.Receiver(node)?.Text == "Integer" && J.Arg(node, 0) is { } value && J.Inner(value) is { Kind: "binary_expression" } mask && J.Op(mask) == "&" && mask.Field("right")?.Text is ("0xff" or "0xFF") && J.Outer(node) is { Kind: "argument_list" } arguments && J.Name(arguments.Parent!) == "append" && !(J.Method(node)?.Text.Contains("'0'", StringComparison.Ordinal) ?? false) && !(J.Method(node)?.Text.Contains("\"0\"", StringComparison.Ordinal) ?? false) ? At(node, "A byte under 16 gives one digit. Use HexFormat, or String.format(\"%02x\").") : null;
}
