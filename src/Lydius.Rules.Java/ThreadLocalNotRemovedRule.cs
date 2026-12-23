using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>ThreadLocal</c> fields on which nothing calls <c>remove()</c>: thread pools keep the value.
/// </summary>
[LydiusRule(
    "java/thread-local-not-removed",
    FindingKind.Sast,
    "ThreadLocal never cleared",
    Severity.Low,
    "ThreadLocal fields on which nothing calls remove(): thread pools keep the value.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5164",
    Group = "Reliability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ThreadLocalNotRemovedRule() : JavaNodeRule("field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Tree.IsType(node.Field("type"), "java.lang.ThreadLocal") && node.Field("declarator")?.Field("name") is { } name && !node.Tree.Nodes("method_invocation").Any(c => J.Name(c) == "remove" && J.Receiver(c)?.Text.EndsWith(name.Text, StringComparison.Ordinal) == true) ? At(name, "Threads of a pool keep the value for the next task. Call remove() when done.") : null;
}
