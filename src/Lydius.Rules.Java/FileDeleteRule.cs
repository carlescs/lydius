using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>file.delete()</c> as a statement: it only returns <c>false</c>.
/// </summary>
[LydiusRule(
    "java/file-delete",
    FindingKind.Sast,
    "File.delete without a reason for failure",
    Severity.Low,
    "file.delete() as a statement: it only returns false.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4042",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class FileDeleteRule() : JavaNodeRule("expression_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Expression(node) is { } call && J.Name(call) == "delete" && J.Args(call).Count == 0 && (J.Is(J.Receiver(call), "java.io.File") || J.IsNew(J.Receiver(call), "java.io.File")) && !J.HasTests(node.Tree) ? At(node, "Nobody learns when it fails. Use Files.delete, which says why.") : null;
}
