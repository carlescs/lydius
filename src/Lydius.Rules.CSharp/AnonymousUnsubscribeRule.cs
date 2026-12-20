using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>SomeEvent -= (s, e) =&gt; …</c> and <c>-= delegate { … }</c>: every lambda or anonymous method is a new delegate,
/// so it never matches the handler that was added and nothing is removed (CWE-401). The handler stays subscribed and
/// keeps its target alive. Keep the delegate in a field or local, or use a named method, and remove that.
/// </summary>
[LydiusRule(
    "csharp/anonymous-unsubscribe",
    FindingKind.Sast,
    "Lambda removed from an event",
    Severity.Medium,
    "Lambdas and anonymous methods removed from events with -=, which never removes anything.",
    HelpUri = "https://cwe.mitre.org/data/definitions/401.html",
    Group = "Reliability")]
public sealed class AnonymousUnsubscribeRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var assignment in root.DescendantNodes().OfType<AssignmentExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (assignment.IsKind(SyntaxKind.SubtractAssignmentExpression)
                && Expressions.Unwrap(assignment.Right) is AnonymousFunctionExpressionSyntax
                && model.GetSymbolInfo(assignment.Left, ct).Symbol is IEventSymbol or null)
            {
                yield return new RuleMatch(
                    assignment,
                    $"A new lambda never matches the handler added to '{assignment.Left}', so '-=' removes nothing and the handler stays subscribed (CWE-401). Keep the delegate in a field or variable, or use a named method, and remove that.");
            }
        }
    }
}
