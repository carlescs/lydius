using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>new Thread(new Thread())</c> and <c>executor.submit(thread)</c>: only its <c>run</c> is used.
/// </summary>
[LydiusRule(
    "java/thread-as-runnable",
    FindingKind.Sast,
    "Thread given where a Runnable is enough",
    Severity.Low,
    "new Thread(new Thread()) and executor.submit(thread): only its run is used.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2438",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ThreadAsRunnableRule() : JavaNodeRule("argument_list")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent is { } call && (J.IsNew(call, "java.lang.Thread") || J.Name(call) is "submit" or "execute") && node.NamedChildren.FirstOrDefault(a => J.IsNew(a, "java.lang.Thread") || J.Is(a, "java.lang.Thread")) is { } thread ? At(thread, "Only its run method is used. Pass a Runnable.") : null;
}
