using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>InputStream.read()</c> methods that return a <c>byte</c> as it is: 0xFF looks like the end.
/// </summary>
[LydiusRule(
    "java/read-returns-signed-byte",
    FindingKind.Sast,
    "read that returns a signed byte",
    Severity.Medium,
    "InputStream.read() methods that return a byte as it is: 0xFF looks like the end.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4517",
    Group = "Reliability")]
public sealed class ReadReturnsSignedByteRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name")?.Text == "read" && J.Parameters(node).Count == 0 && node.Field("type")?.Text == "int" && node.Field("body") is { } body && J.Own(body).FirstOrDefault(n => n.Kind == "return_statement" && n.NamedChildren.FirstOrDefault() is { Kind: "array_access" } element && J.TypeOf(element.Field("array")) is { Kind: "array_type" } type && type.Field("element")?.Text == "byte") is { } result ? At(result, "The byte 0xFF becomes -1, which means the end. Write & 0xff.") : null;
}
