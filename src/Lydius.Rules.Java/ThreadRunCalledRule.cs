using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>thread.run()</c> runs the work in the current thread; <c>start()</c> runs it in the new one.
/// </summary>
[LydiusRule(
    "java/thread-run-called",
    FindingKind.Sast,
    "run called on a thread",
    Severity.High,
    "thread.run() runs the work in the current thread; start() runs it in the new one.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1217",
    Group = "Reliability")]
public sealed class ThreadRunCalledRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "run" && J.Args(node).Count == 0 && J.Receiver(node) is { } receiver && (J.Is(receiver, "java.lang.Thread") || J.IsNew(J.Inner(receiver), "java.lang.Thread")) ? At(node, "This runs in the current thread. Call start().") : null;
}
