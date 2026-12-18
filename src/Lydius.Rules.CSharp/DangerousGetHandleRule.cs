using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>SafeHandle.DangerousGetHandle()</c>: the raw handle it returns is not reference-counted, so another thread can
/// release the handle (and the OS reuse its value) while it is still in use, a use-after-free on handles (CWE-416).
/// Pass the <c>SafeHandle</c> itself to P/Invoke, or wrap the use in <c>DangerousAddRef</c>/<c>DangerousRelease</c>.
/// Calls in a method that also calls <c>DangerousAddRef</c> are left out.
/// </summary>
[LydiusRule(
    "csharp/dangerous-get-handle",
    FindingKind.Sast,
    "SafeHandle.DangerousGetHandle",
    Severity.Low,
    "SafeHandle.DangerousGetHandle without DangerousAddRef, which can use a handle after it was released.",
    HelpUri = "https://cwe.mitre.org/data/definitions/416.html",
    Group = "Reliability")]
public sealed class DangerousGetHandleRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (Expressions.NameOf(invocation.Expression) == "DangerousGetHandle"
                && CallTarget.Of(invocation, model, ct) is { } call
                && (call.ContainingType?.Is("System.Runtime.InteropServices.SafeHandle") == true || call.ReceiverTypes.Any(t => t.Is("System.Runtime.InteropServices.SafeHandle")))
                && !AddsRef(invocation))
            {
                yield return new RuleMatch(
                    invocation,
                    "DangerousGetHandle returns a raw handle that another thread can release (and the OS reuse) while it is still in use (CWE-416). Pass the SafeHandle itself, or surround the use with DangerousAddRef and DangerousRelease.");
            }
        }
    }

    private static bool AddsRef(SyntaxNode node) =>
        node.Ancestors().FirstOrDefault(a => a is BaseMethodDeclarationSyntax or LocalFunctionStatementSyntax or AccessorDeclarationSyntax) is { } member
        && member.DescendantNodes().OfType<InvocationExpressionSyntax>().Any(i => Expressions.NameOf(i.Expression) == "DangerousAddRef");
}
