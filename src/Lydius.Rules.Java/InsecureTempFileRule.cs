using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>File.createTempFile(…)</c>, <c>delete()</c> and <c>mkdir()</c> on the same variable: someone else can create it
/// in between.
/// </summary>
[LydiusRule(
    "java/insecure-temp-file",
    FindingKind.Sast,
    "Temporary directory made in steps",
    Severity.High,
    "File.createTempFile(…), delete() and mkdir() on the same variable: someone else can create it in between.",
    HelpUri = "https://cwe.mitre.org/data/definitions/379.html",
    Group = "Security configuration")]
public sealed class InsecureTempFileRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is "mkdir" or "mkdirs" && J.Receiver(node) is { Kind: "identifier" } file && J.Method(node) is { } method && J.VariableOf(file)?.Value is { } value && J.Name(value) == "createTempFile" && method.Descendants("method_invocation").Any(c => J.Name(c) == "delete" && J.Receiver(c)?.Text == file.Text && c.StartIndex < node.StartIndex) ? At(node, "Someone else can create it in between (CWE-379). Use Files.createTempDirectory.") : null;
}
