using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>ThreadGroup</c> methods are unsafe or do nothing.
/// </summary>
[LydiusRule(
    "java/thread-group",
    FindingKind.Sast,
    "ThreadGroup used",
    Severity.Low,
    "ThreadGroup methods are unsafe or do nothing.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3014",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class ThreadGroupRule() : JavaNodeRule("object_creation_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsNew(node, "java.lang.ThreadGroup") ? At(node, "Its methods are unsafe or do nothing. Use an ExecutorService.") : null;
}
