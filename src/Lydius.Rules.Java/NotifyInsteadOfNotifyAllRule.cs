using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>notify()</c> wakes one thread of those waiting, maybe not the one that can go on.
/// </summary>
[LydiusRule(
    "java/notify-instead-of-notify-all",
    FindingKind.Sast,
    "notify",
    Severity.Low,
    "notify() wakes one thread of those waiting, maybe not the one that can go on.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2446",
    Group = "Reliability")]
public sealed class NotifyInsteadOfNotifyAllRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "notify" && J.Args(node).Count == 0 && node.Tree.Nodes("method_declaration").All(m => m.Field("name")?.Text != "notify") && (J.Receiver(node) is null or { Kind: "this" } || node.Ancestors().Any(a => a.Kind == "synchronized_statement")) ? At(node, "The thread it wakes may not be the one that can go on. Use notifyAll().") : null;
}
