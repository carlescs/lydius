using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>throw</c> in a finalizer (<c>~C() { throw …; }</c>), outside any <c>try</c> that could catch it: an exception that
/// escapes a finalizer ends the process (CWE-248). Throws inside a <c>try</c> block with a <c>catch</c>, and in
/// lambdas or local functions, are left alone.
/// </summary>
[LydiusRule(
    "csharp/finalizer-throws",
    FindingKind.Sast,
    "Finalizer throws",
    Severity.Medium,
    "throw statements and expressions in finalizers, which crash the process.",
    HelpUri = "https://cwe.mitre.org/data/definitions/248.html",
    Group = "Reliability")]
public sealed class FinalizerThrowsRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var finalizer in root.DescendantNodes().OfType<DestructorDeclarationSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            foreach (var node in finalizer.DescendantNodes().Where(n => n is ThrowStatementSyntax or ThrowExpressionSyntax))
            {
                if (!Expressions.IsInNestedFunction(node, finalizer) && !IsCaught(node, finalizer))
                {
                    yield return new RuleMatch(
                        node,
                        "An exception that leaves a finalizer ends the process (CWE-248). Do not throw here: release what you can and log the problem instead.");
                }
            }
        }
    }

    private static bool IsCaught(SyntaxNode node, SyntaxNode finalizer)
    {
        for (var current = node; current is not null && current != finalizer; current = current.Parent)
        {
            if (current.Parent is TryStatementSyntax { Catches.Count: > 0 } tryStatement && tryStatement.Block == current)
            {
                return true;
            }
        }

        return false;
    }
}
