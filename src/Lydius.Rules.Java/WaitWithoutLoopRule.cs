using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>wait()</c> and <c>condition.await()</c> that are not in a <c>while</c>: threads also wake up without a reason.
/// </summary>
[LydiusRule(
    "java/wait-without-loop",
    FindingKind.Sast,
    "wait outside a loop",
    Severity.Medium,
    "wait() and condition.await() that are not in a while: threads also wake up without a reason.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2274",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class WaitWithoutLoopRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        (J.Name(node) == "wait" && J.Receiver(node) is null or { Kind: "this" } && J.Methods(node.Tree, "wait").Count == 0 || J.Name(node) == "wait" && node.Ancestors().Any(a => a.Kind == "synchronized_statement") || J.Name(node) == "await" && J.Is(J.Receiver(node), "java.util.concurrent.locks.Condition")) && !node.Ancestors().TakeWhile(a => a.Kind is not ("method_declaration" or "class_body")).Any(J.IsLoop) && !(J.Method(node) is { } method && method.Field("name")?.Text is "await" or "wait") ? At(node, "Threads also wake up without a reason. Test the condition in a while around this.") : null;
}
