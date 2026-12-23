using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>thread.start()</c> in a constructor: the thread can see the object before it is complete.
/// </summary>
[LydiusRule(
    "java/thread-started-in-constructor",
    FindingKind.Sast,
    "Thread started in a constructor",
    Severity.Medium,
    "thread.start() in a constructor: the thread can see the object before it is complete.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2693",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class ThreadStartedInConstructorRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "start" && J.Args(node).Count == 0 && (J.Is(J.Receiver(node), "java.lang.Thread") || J.IsNew(J.Receiver(node), "java.lang.Thread")) && J.Function(node) is { Kind: "constructor_declaration" } constructor && !J.Has(J.Owner(constructor)!, "final") ? At(node, "The thread can see the object before it is complete. Start it in a method.") : null;
}
