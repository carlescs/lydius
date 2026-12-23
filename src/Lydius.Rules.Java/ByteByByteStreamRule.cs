using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Subclasses of <c>OutputStream</c>, <c>InputStream</c> and their filters that write <c>write(int)</c> or
/// <c>read()</c> and not the method for arrays.
/// </summary>
[LydiusRule(
    "java/byte-by-byte-stream",
    FindingKind.Sast,
    "Stream that only moves one byte at a time",
    Severity.Low,
    "Subclasses of OutputStream, InputStream and their filters that write write(int) or read() and not the method for arrays.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4349",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class ByteByByteStreamRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Superclass(node) is { } parent && node.Tree.IsAnyType(parent, "java.io.OutputStream", "java.io.FilterOutputStream", "java.io.InputStream", "java.io.FilterInputStream") && (J.Simple(parent).EndsWith("OutputStream", StringComparison.Ordinal) ? J.MethodNamed(node, "write", 1) is not null && J.MethodNamed(node, "write", 3) is null : J.MethodNamed(node, "read", 0) is not null && J.MethodNamed(node, "read", 3) is null))
        {
            return At(node.Field("name")!, "Arrays then go one byte at a time. Override the method that takes an array, an offset and a length.");
        }

        return null;
    }
}
