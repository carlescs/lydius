using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Constant paths under <c>/tmp</c> and <c>/var/tmp</c>, and <c>System.getenv("TMPDIR")</c>.
/// </summary>
[LydiusRule(
    "java/public-writable-directory",
    FindingKind.Sast,
    "File in a directory that everyone can write to",
    Severity.Low,
    "Constant paths under /tmp and /var/tmp, and System.getenv(\"TMPDIR\").",
    HelpUri = "https://cwe.mitre.org/data/definitions/377.html",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class PublicWritableDirectoryRule() : JavaNodeRule("string_literal", "method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Kind == "string_literal")
        {
            // lydius:allow csharp/public-writable-directory: the folders this rule looks for; nothing is written there.
            return J.Text(node) is { } text && (text.StartsWith("/tmp/", StringComparison.Ordinal) || text.StartsWith("/var/tmp/", StringComparison.Ordinal) || text.StartsWith("/dev/shm/", StringComparison.Ordinal)) && J.Outer(node) is { Kind: "argument_list" } && !J.HasTests(node.Tree) ? At(node, "Others can create or replace this file first (CWE-377). Use Files.createTempDirectory.") : null;
        }

        return J.IsStaticCall(node, "java.lang.System", "getenv") && J.Text(J.Arg(node, 0)) is "TMPDIR" or "TMP" or "TEMPDIR" ? At(node, "Others can write there (CWE-377). Use Files.createTempDirectory.") : null;
    }
}
