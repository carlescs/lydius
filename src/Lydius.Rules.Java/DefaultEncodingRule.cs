using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>new FileReader(file)</c>, <c>new InputStreamReader(stream)</c>, <c>text.getBytes()</c> and <c>new
/// String(bytes)</c> without a charset (since Java 18 the default is UTF-8), and charsets given by name.
/// </summary>
[LydiusRule(
    "java/default-encoding",
    FindingKind.Sast,
    "Text read or written in the encoding of the machine",
    Severity.Medium,
    "new FileReader(file), new InputStreamReader(stream), text.getBytes() and new String(bytes) without a charset (since Java 18 the default is UTF-8), and charsets given by name.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1943",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class DefaultEncodingRule() : JavaNodeRule("object_creation_expression", "method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Kind == "object_creation_expression" ? J.IsNew(node, "java.io.InputStreamReader", "java.io.OutputStreamWriter", "java.io.FileReader", "java.io.FileWriter") && J.Args(node).Count == 1 || J.IsNew(node, "java.io.FileWriter") && J.Arg(node, 1)?.Kind is "true" or "false" && J.Args(node).Count == 2 || J.IsNew(node, "java.lang.String") && J.Args(node) is [{ } bytes] && J.TypeOf(bytes)?.Text == "byte[]" ? At(node, "Before Java 18 this depends on the machine. Pass StandardCharsets.UTF_8.") : null
            : J.Name(node) == "getBytes" && (J.Args(node).Count == 0 && J.IsString(J.Receiver(node)) && J.Receiver(node)!.Kind != "string_literal" ? true : J.Text(J.Arg(node, 0)) is { } name && name.ToUpperInvariant() is "UTF-8" or "US-ASCII" or "ISO-8859-1") || J.IsStaticCall(node, "java.nio.charset.Charset", "forName") && J.Text(J.Arg(node, 0))?.ToUpperInvariant() is "UTF-8" or "US-ASCII" or "ISO-8859-1" ? At(node, "Pass StandardCharsets.UTF_8 (or another of its constants): it cannot be mistyped, and does not depend on the machine.") : null;
}
