using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>Thread.Suspend()</c> and <c>Thread.Resume()</c>: a thread suspended at an arbitrary point may hold a lock (also
/// one inside the runtime), and every thread that needs it then deadlocks (CWE-833). Both are obsolete; coordinate
/// threads with events, semaphores or cancellation tokens.
/// </summary>
[LydiusRule(
    "csharp/thread-suspend-resume",
    FindingKind.Sast,
    "Thread.Suspend or Thread.Resume",
    Severity.Medium,
    "Thread.Suspend and Thread.Resume, which can deadlock the process.",
    HelpUri = "https://cwe.mitre.org/data/definitions/833.html",
    Group = "Reliability")]
public sealed class ThreadSuspendResumeRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (Expressions.NameOf(invocation.Expression) is "Suspend" or "Resume"
                && CallTarget.Of(invocation, model, ct) is { } call
                && (call.ContainingType?.Is("System.Threading.Thread") == true || call.Symbol is null && call.ReceiverTypes.Any(t => t.Is("System.Threading.Thread"))))
            {
                yield return new RuleMatch(
                    invocation,
                    $"Thread.{call.Name} stops or starts a thread at an arbitrary point, possibly while it holds a lock, which can deadlock the process (CWE-833). Coordinate the threads with an event, semaphore or cancellation token instead.");
            }
        }
    }
}
