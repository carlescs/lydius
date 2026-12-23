using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>this.wait()</c>, <c>notify()</c> in a method that is not <c>synchronized</c> and has no <c>synchronized</c>
/// block: they throw.
/// </summary>
[LydiusRule(
    "java/wait-without-lock",
    FindingKind.Sast,
    "wait or notify without holding the lock",
    Severity.High,
    "this.wait(), notify() in a method that is not synchronized and has no synchronized block: they throw.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2273",
    Group = "Reliability")]
public sealed class WaitWithoutLockRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is "notify" or "notifyAll" or "wait" && J.Args(node).Count < 2 && J.Receiver(node) is null or { Kind: "this" } && node.Tree.Nodes("method_declaration").All(m => m.Field("name")?.Text != J.Name(node)) && J.Method(node) is { } method && !J.Has(method, "synchronized") && !node.Ancestors().Any(a => a.Kind == "synchronized_statement") && !J.Has(method, "private") && !method.Descendants("method_invocation").Any(c => J.Name(c) == "holdsLock")
            ? At(node, "Without the lock this throws an IllegalMonitorStateException. Make the method synchronized.") : null;
}
