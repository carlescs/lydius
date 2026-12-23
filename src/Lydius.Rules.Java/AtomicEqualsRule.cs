using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>AtomicInteger.equals</c> compares the objects, not the numbers in them.
/// </summary>
[LydiusRule(
    "java/atomic-equals",
    FindingKind.Sast,
    "equals on an atomic value",
    Severity.Medium,
    "AtomicInteger.equals compares the objects, not the numbers in them.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2204",
    Group = "Reliability")]
public sealed class AtomicEqualsRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "equals" && J.Args(node).Count == 1 && J.Is(J.Receiver(node), "java.util.concurrent.atomic.AtomicInteger", "java.util.concurrent.atomic.AtomicLong", "java.util.concurrent.atomic.AtomicBoolean") ? At(node, "This compares the objects, not their values. Compare get().") : null;
}
