using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>System.runFinalizersOnExit</c> and <c>Runtime.runFinalizersOnExit</c>: objects are finalized while other
/// threads use them.
/// </summary>
[LydiusRule(
    "java/finalizers-on-exit",
    FindingKind.Sast,
    "runFinalizersOnExit",
    Severity.High,
    "System.runFinalizersOnExit and Runtime.runFinalizersOnExit: objects are finalized while other threads use them.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2151",
    Group = "Reliability")]
public sealed class FinalizersOnExitRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "runFinalizersOnExit" && J.Receiver(node)?.Text is "System" or "Runtime" ? At(node, "Other threads may still use the objects. Use Runtime.addShutdownHook.") : null;
}
