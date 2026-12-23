using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>ScheduledThreadPoolExecutor.setMaximumPoolSize</c> does nothing: its queue has no limit.
/// </summary>
[LydiusRule(
    "java/ignored-pool-maximum",
    FindingKind.Sast,
    "Maximum size of a scheduled pool",
    Severity.Low,
    "ScheduledThreadPoolExecutor.setMaximumPoolSize does nothing: its queue has no limit.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9132",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class IgnoredPoolMaximumRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "setMaximumPoolSize" && J.Is(J.Receiver(node), "java.util.concurrent.ScheduledThreadPoolExecutor") ? At(node, "It does nothing, as the queue has no limit. Set the core size.") : null;
}
