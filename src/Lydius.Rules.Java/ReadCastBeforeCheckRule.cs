using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>(byte) stream.read()</c>: the end, -1, becomes a normal value.
/// </summary>
[LydiusRule(
    "java/read-cast-before-check",
    FindingKind.Sast,
    "read cast to byte or char before the check for the end",
    Severity.Medium,
    "(byte) stream.read(): the end, -1, becomes a normal value.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9130",
    Group = "Reliability")]
public sealed class ReadCastBeforeCheckRule() : JavaNodeRule("cast_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("type")?.Text is "byte" or "char" && node.Field("value") is { } value && J.Name(value) == "read" && J.Args(value).Count == 0 && J.Is(J.Receiver(value), "java.io.InputStream", "java.io.Reader", "java.io.FileInputStream", "java.io.BufferedReader", "java.io.BufferedInputStream", "java.io.FileReader", "java.io.InputStreamReader") ? At(node, "The end of the stream, -1, looks like data after the cast. Keep the int and test it first.") : null;
}
