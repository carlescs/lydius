using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>file.deleteOnExit()</c>: the paths pile up in memory, and nothing is deleted after a crash.
/// </summary>
[LydiusRule(
    "java/delete-on-exit",
    FindingKind.Sast,
    "deleteOnExit",
    Severity.Low,
    "file.deleteOnExit(): the paths pile up in memory, and nothing is deleted after a crash.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2308",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class DeleteOnExitRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "deleteOnExit" && J.Args(node).Count == 0 && !J.HasTests(node.Tree) ? At(node, "The list only grows while the program runs. Delete the file when done.") : null;
}
