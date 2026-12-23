using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>new ScheduledThreadPoolExecutor(0)</c> and <c>newScheduledThreadPool(0)</c> may never run anything, or keep a
/// processor busy.
/// </summary>
[LydiusRule(
    "java/scheduled-pool-without-threads",
    FindingKind.Sast,
    "Scheduled pool without threads",
    Severity.High,
    "new ScheduledThreadPoolExecutor(0) and newScheduledThreadPool(0) may never run anything, or keep a processor busy.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2122",
    Group = "Reliability")]
public sealed class ScheduledPoolWithoutThreadsRule() : JavaNodeRule("object_creation_expression", "method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        (J.IsNew(node, "java.util.concurrent.ScheduledThreadPoolExecutor") || J.IsStaticCall(node, "java.util.concurrent.Executors", "newScheduledThreadPool")) && J.Args(node) is [{ Text: "0" }, ..] || J.Name(node) == "setCorePoolSize" && J.Args(node) is [{ Text: "0" }] && J.Is(J.Receiver(node), "java.util.concurrent.ScheduledThreadPoolExecutor") ? At(node, "Give it at least one thread.") : null;
}
