using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Thread.sleep</c> in <c>synchronized</c> code: every other thread waits as well.
/// </summary>
[LydiusRule(
    "java/sleep-with-lock",
    FindingKind.Sast,
    "Sleep while holding a lock",
    Severity.Medium,
    "Thread.sleep in synchronized code: every other thread waits as well.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2276",
    Group = "Reliability")]
public sealed class SleepWithLockRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsStaticCall(node, "java.lang.Thread", "sleep") && (node.Ancestors().TakeWhile(a => a.Kind is not ("lambda_expression" or "class_body")).Any(a => a.Kind == "synchronized_statement") || J.Method(node) is { } method && J.Has(method, "synchronized")) ? At(node, "Everyone who needs the lock waits too. Use wait(…), which gives it back.") : null;
}
