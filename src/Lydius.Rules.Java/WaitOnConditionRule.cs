using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>condition.wait()</c> instead of <c>await()</c>.
/// </summary>
[LydiusRule(
    "java/wait-on-condition",
    FindingKind.Sast,
    "wait called on a Condition",
    Severity.Medium,
    "condition.wait() instead of await().",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1844",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class WaitOnConditionRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is "wait" or "notify" or "notifyAll" && J.Is(J.Receiver(node), "java.util.concurrent.locks.Condition") ? At(node, "This is the method of Object. Use await, signal or signalAll.") : null;
}
