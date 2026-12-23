using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>synchronized (lock)</c> for a <c>java.util.concurrent</c> lock: code that calls <c>lock()</c> does not wait for
/// it.
/// </summary>
[LydiusRule(
    "java/synchronized-on-lock",
    FindingKind.Sast,
    "synchronized on a Lock",
    Severity.Medium,
    "synchronized (lock) for a java.util.concurrent lock: code that calls lock() does not wait for it.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2442",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class SynchronizedOnLockRule() : JavaNodeRule("synchronized_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.NamedChildren.FirstOrDefault(c => c.Kind == "parenthesized_expression") is { } holder && J.Is(J.Inner(holder), "java.util.concurrent.locks.Lock", "java.util.concurrent.locks.ReentrantLock", "java.util.concurrent.locks.ReadWriteLock", "java.util.concurrent.locks.ReentrantReadWriteLock") ? At(holder, "Code that calls lock() does not wait for this. Use lock() and unlock().") : null;
}
