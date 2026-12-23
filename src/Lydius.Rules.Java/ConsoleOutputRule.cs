using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>System.out</c> and <c>System.err</c>.
/// </summary>
[LydiusRule(
    "java/console-output",
    FindingKind.Sast,
    "Console used for messages",
    Severity.Low,
    "System.out and System.err.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-106",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ConsoleOutputRule() : JavaNodeRule("field_access")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Text is "System.out" or "System.err" && node.Parent?.Kind == "method_invocation" && !(J.Method(node)?.Field("name")?.Text == "main") ? At(node, "Use a logger, which has levels and a place to write to.") : null;
}
