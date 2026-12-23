using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>PosixFilePermission.OTHERS_*</c>, <c>"rwxrwxrwx"</c>, <c>setWritable(true, false)</c> and <c>chmod 777</c>.
/// </summary>
[LydiusRule(
    "java/world-accessible-file",
    FindingKind.Sast,
    "File that everyone can use",
    Severity.Medium,
    "PosixFilePermission.OTHERS_*, \"rwxrwxrwx\", setWritable(true, false) and chmod 777.",
    HelpUri = "https://cwe.mitre.org/data/definitions/732.html",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class WorldAccessibleFileRule() : JavaNodeRule("method_invocation", "field_access")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Kind == "field_access")
        {
            return node.Field("object")?.Text == "PosixFilePermission" && node.Field("field")?.Text is "OTHERS_READ" or "OTHERS_WRITE" or "OTHERS_EXECUTE" && J.Outer(node) is { Kind: "argument_list" } arguments && J.Name(arguments.Parent!) is "add" or "of" or "asList" ? At(node, "Every user of the machine gets this (CWE-732). Leave it to the owner and group.") : null;
        }

        return J.Name(node) == "fromString" && J.Receiver(node)?.Text.EndsWith("PosixFilePermissions", StringComparison.Ordinal) == true && J.Text(J.Arg(node, 0)) is { Length: 9 } text && !text.EndsWith("---", StringComparison.Ordinal) || J.Name(node) is "setWritable" or "setReadable" or "setExecutable" && J.Args(node) is [{ Kind: "true" }, { Kind: "false" }] || J.Name(node) is "exec" && J.Text(J.Arg(node, 0)) is { } command && command.StartsWith("chmod ", StringComparison.Ordinal) && command.Contains("777", StringComparison.Ordinal)
                ? At(node, "Every user of the machine gets this (CWE-732). Leave it to the owner and group.") : null;
    }
}
