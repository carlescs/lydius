using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>stream.read(buffer);</c>, <c>skip(n);</c> and <c>readLine();</c> as statements: they may read less than asked.
/// </summary>
[LydiusRule(
    "java/ignored-read",
    FindingKind.Sast,
    "Result of read ignored",
    Severity.Medium,
    "stream.read(buffer);, skip(n); and readLine(); as statements: they may read less than asked.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2674",
    Group = "Reliability")]
public sealed class IgnoredReadRule() : JavaNodeRule("expression_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Expression(node) is { Kind: "method_invocation" } call && (J.Name(call) is "read" && J.Args(call).Count is 1 or 3 && J.Is(J.Receiver(call), "java.io.InputStream", "java.io.FileInputStream", "java.io.BufferedInputStream", "java.io.Reader", "java.io.FileReader", "java.io.BufferedReader", "java.io.InputStreamReader", "java.io.DataInputStream") || J.Name(call) == "skip" && J.Is(J.Receiver(call), "java.io.InputStream", "java.io.FileInputStream"))
            ? At(node, "It may read less than asked, and only the result says so. Use it, or readNBytes.") : null;
}
