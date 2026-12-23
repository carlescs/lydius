using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>thread.wait()</c> and <c>thread.notify()</c>: the JVM uses the same monitor for the thread's state.
/// </summary>
[LydiusRule(
    "java/thread-as-monitor",
    FindingKind.Sast,
    "wait or notify on a Thread",
    Severity.Medium,
    "thread.wait() and thread.notify(): the JVM uses the same monitor for the thread's state.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2236",
    Group = "Reliability")]
public sealed class ThreadAsMonitorRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is "wait" or "notify" or "notifyAll" && J.Is(J.Receiver(node), "java.lang.Thread") ? At(node, "The JVM uses this monitor itself. Use an object of your own.") : null;
}
