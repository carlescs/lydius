using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>setPriority</c> and <c>setDaemon(false)</c> on <c>Thread.ofVirtual()</c> and <c>startVirtualThread</c> threads.
/// </summary>
[LydiusRule(
    "java/virtual-thread-settings",
    FindingKind.Sast,
    "Setting that virtual threads ignore",
    Severity.Low,
    "setPriority and setDaemon(false) on Thread.ofVirtual() and startVirtualThread threads.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6901",
    Group = "Reliability")]
public sealed class VirtualThreadSettingsRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is "setPriority" or "setDaemon" or "getThreadGroup" && J.VariableOf(J.Receiver(node)) is { Value: { Kind: "method_invocation" } created } && J.Chain(created).Any(c => J.Name(c) is "ofVirtual" or "startVirtualThread") ? At(node, "Virtual threads ignore this, or throw. Remove it.") : null;
}
