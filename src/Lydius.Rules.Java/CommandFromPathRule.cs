using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Runtime.exec</c> and <c>ProcessBuilder</c> with a constant command without its directory.
/// </summary>
[LydiusRule(
    "java/command-from-path",
    FindingKind.Sast,
    "Command looked up in PATH",
    Severity.Low,
    "Runtime.exec and ProcessBuilder with a constant command without its directory.",
    HelpUri = "https://cwe.mitre.org/data/definitions/426.html",
    Group = "Security configuration",
    IsSecurityHotspot = true,
    EnabledByDefault = false)]
public sealed class CommandFromPathRule() : JavaNodeRule("method_invocation", "object_creation_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        (J.Name(node) == "exec" && J.Receiver(node) is { } runtime && (J.Name(runtime) == "getRuntime" || J.Is(runtime, "java.lang.Runtime")) || J.IsNew(node, "java.lang.ProcessBuilder")) && J.Text(J.Arg(node, 0)) is { Length: > 0 } command && !command.Contains('/', StringComparison.Ordinal) && !command.Contains('\\', StringComparison.Ordinal) ? At(node, "Someone who can change PATH, or write to one of its directories, picks the program (CWE-426). Write the full path.") : null;
}
