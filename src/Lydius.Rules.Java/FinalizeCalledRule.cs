using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>finalize()</c> called by code: the object is cleaned up while still in use, and again by the garbage collector.
/// </summary>
[LydiusRule(
    "java/finalize-called",
    FindingKind.Sast,
    "finalize called",
    Severity.Medium,
    "finalize() called by code: the object is cleaned up while still in use, and again by the garbage collector.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1111",
    Group = "Reliability")]
public sealed class FinalizeCalledRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "finalize" && J.Args(node).Count == 0 && J.Receiver(node)?.Kind != "super" ? At(node, "Only the garbage collector calls this. Write a close() method.") : null;
}
