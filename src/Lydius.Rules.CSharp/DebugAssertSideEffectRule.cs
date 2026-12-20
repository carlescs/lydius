using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>Debug.Assert</c> conditions that change state: assignments, increments, and calls such as <c>list.Remove(x)</c>,
/// <c>queue.Dequeue()</c> or <c>dict.TryAdd(k, v)</c>. Release builds drop the whole call, so the change happens only in
/// debug builds and the two behave differently (CWE-489).
/// </summary>
[LydiusRule(
    "csharp/debug-assert-side-effect",
    FindingKind.Sast,
    "Debug.Assert with a side effect",
    Severity.Low,
    "Debug.Assert conditions that assign, increment or call state-changing methods, which release builds skip.",
    HelpUri = "https://cwe.mitre.org/data/definitions/489.html",
    Group = "Reliability")]
public sealed class DebugAssertSideEffectRule : ICSharpRule
{
    private static readonly string[] ChangingPrefixes =
        ["Add", "Remove", "Insert", "Clear", "Push", "Pop", "Enqueue", "Dequeue", "TryAdd", "TryRemove", "TryDequeue", "TryPop", "TryTake", "MoveNext", "Set", "Delete", "Update", "Save", "Write", "Increment", "Decrement", "Exchange"];

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (invocation.ArgumentList.Arguments is not [var condition, ..]
                || Expressions.NameOf(invocation.Expression) != "Assert"
                || CallTarget.Of(invocation, model, ct)?.ContainingType is not { } type
                || !type.Is("System.Diagnostics.Debug")
                || SideEffect(condition.Expression) is not { } effect)
            {
                continue;
            }

            yield return new RuleMatch(
                invocation,
                $"'{effect}' changes state inside Debug.Assert, which release builds remove, so release and debug builds behave differently (CWE-489). Do the change before the assertion and assert on its result.");
        }
    }

    private static SyntaxNode? SideEffect(ExpressionSyntax condition) =>
        condition.DescendantNodesAndSelf().FirstOrDefault(n =>
            n is AssignmentExpressionSyntax
            || n.Kind() is SyntaxKind.PreIncrementExpression or SyntaxKind.PreDecrementExpression or SyntaxKind.PostIncrementExpression or SyntaxKind.PostDecrementExpression
            || n is InvocationExpressionSyntax call && Expressions.NameOf(call.Expression) is { } name
                && ChangingPrefixes.Any(p => name.StartsWith(p, StringComparison.Ordinal) && (name.Length == p.Length || char.IsUpper(name[p.Length]))));
}
