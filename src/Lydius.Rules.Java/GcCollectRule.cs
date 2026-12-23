using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>System.gc()</c> and <c>Runtime.gc()</c>.
/// </summary>
[LydiusRule(
    "java/gc-collect",
    FindingKind.Sast,
    "Garbage collection forced",
    Severity.Low,
    "System.gc() and Runtime.gc().",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1215",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class GcCollectRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "gc" && J.Args(node).Count == 0 && (J.Receiver(node)?.Text == "System" || J.Receiver(node) is { } receiver && (J.Name(receiver) == "getRuntime" || J.Is(receiver, "java.lang.Runtime"))) ? At(node, "The JVM knows better when. This stops the program for long.") : null;
}
