using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>for</c> loops whose counter can never meet the condition the way it is written (CWE-835): the update moves the
/// counter away from the bound (<c>for (i = 0; i &lt; n; i--)</c>, which runs until it overflows), or the condition is
/// already false for the starting value (<c>for (i = 0; i &gt; 10; i++)</c>, which never runs). Only loops with one
/// counter, compared directly with a bound and changed by <c>++</c>, <c>--</c>, <c>+=</c> or <c>-=</c> by a constant,
/// are checked; the "never runs" check needs constant start and bound.
/// </summary>
[LydiusRule(
    "csharp/broken-for-loop",
    FindingKind.Sast,
    "Broken for loop",
    Severity.Medium,
    "for loops whose update moves the counter away from its bound, or whose condition is false from the start.",
    HelpUri = "https://cwe.mitre.org/data/definitions/835.html",
    Group = "Reliability")]
public sealed class BrokenForLoopRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var loop in root.DescendantNodes().OfType<ForStatementSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (loop is not { Condition: BinaryExpressionSyntax condition, Incrementors: [var incrementor] }
                || CounterOf(incrementor) is not { } counter
                || Upward(condition, counter) is not { } upward
                || Step(incrementor, counter, model, ct) is not ({ } step and not 0))
            {
                continue;
            }

            if ((step > 0) != upward)
            {
                yield return new RuleMatch(
                    incrementor,
                    $"'{counter}' moves away from the bound in '{condition}', so the loop never reaches it and runs until the counter overflows (CWE-835). Turn the update around or fix the condition.");
            }
            else if (Start(loop, counter, model, ct) is { } start && Expressions.IntegerConstant(Other(condition, counter), model, ct) is { } limit
                && !Holds(condition, counter, start, limit))
            {
                yield return new RuleMatch(
                    condition,
                    $"'{condition}' is already false when '{counter}' starts at {start}, so the loop body never runs. Check the comparison and the start value.");
            }
        }
    }

    private static string? CounterOf(ExpressionSyntax incrementor) => incrementor switch
    {
        PostfixUnaryExpressionSyntax { Operand: IdentifierNameSyntax id } => id.Identifier.ValueText,
        PrefixUnaryExpressionSyntax { Operand: IdentifierNameSyntax id } => id.Identifier.ValueText,
        AssignmentExpressionSyntax { Left: IdentifierNameSyntax id } => id.Identifier.ValueText,
        _ => null,
    };

    /// <summary>Whether the condition holds while the counter stays below the bound (true) or above it (false).</summary>
    private static bool? Upward(BinaryExpressionSyntax condition, string counter)
    {
        bool? lessThan = condition.Kind() switch
        {
            SyntaxKind.LessThanExpression or SyntaxKind.LessThanOrEqualExpression => true,
            SyntaxKind.GreaterThanExpression or SyntaxKind.GreaterThanOrEqualExpression => false,
            _ => null,
        };
        if (lessThan is null)
        {
            return null;
        }

        var onLeft = Expressions.Unwrap(condition.Left) is IdentifierNameSyntax l && l.Identifier.ValueText == counter;
        var onRight = Expressions.Unwrap(condition.Right) is IdentifierNameSyntax r && r.Identifier.ValueText == counter;
        if (onLeft == onRight)
        {
            return null;
        }

        return onLeft ? lessThan : !lessThan;
    }

    private static ExpressionSyntax Other(BinaryExpressionSyntax condition, string counter) =>
        Expressions.Unwrap(condition.Left) is IdentifierNameSyntax l && l.Identifier.ValueText == counter ? condition.Right : condition.Left;

    private static long? Step(ExpressionSyntax incrementor, string counter, SemanticModel model, CancellationToken ct) => incrementor switch
    {
        PostfixUnaryExpressionSyntax { Operand: IdentifierNameSyntax id } p when id.Identifier.ValueText == counter =>
            p.IsKind(SyntaxKind.PostIncrementExpression) ? 1 : -1,
        PrefixUnaryExpressionSyntax { Operand: IdentifierNameSyntax id } p when id.Identifier.ValueText == counter
            && p.Kind() is SyntaxKind.PreIncrementExpression or SyntaxKind.PreDecrementExpression =>
            p.IsKind(SyntaxKind.PreIncrementExpression) ? 1 : -1,
        AssignmentExpressionSyntax { Left: IdentifierNameSyntax id } a when id.Identifier.ValueText == counter
            && Expressions.IntegerConstant(a.Right, model, ct) is { } amount =>
            a.Kind() switch
            {
                SyntaxKind.AddAssignmentExpression => amount,
                SyntaxKind.SubtractAssignmentExpression => -amount,
                _ => null,
            },
        _ => null,
    };

    private static long? Start(ForStatementSyntax loop, string counter, SemanticModel model, CancellationToken ct)
    {
        if (loop.Declaration?.Variables.FirstOrDefault(v => v.Identifier.ValueText == counter)?.Initializer?.Value is { } declared)
        {
            return Expressions.IntegerConstant(declared, model, ct);
        }

        return loop.Initializers.OfType<AssignmentExpressionSyntax>()
            .FirstOrDefault(a => a.Left is IdentifierNameSyntax id && id.Identifier.ValueText == counter)?.Right is { } assigned
            ? Expressions.IntegerConstant(assigned, model, ct)
            : null;
    }

    private static bool Holds(BinaryExpressionSyntax condition, string counter, long start, long limit)
    {
        var counterOnLeft = Expressions.Unwrap(condition.Left) is IdentifierNameSyntax l && l.Identifier.ValueText == counter;
        var (a, b) = counterOnLeft ? (start, limit) : (limit, start);
        return condition.Kind() switch
        {
            SyntaxKind.LessThanExpression => a < b,
            SyntaxKind.LessThanOrEqualExpression => a <= b,
            SyntaxKind.GreaterThanExpression => a > b,
            _ => a >= b,
        };
    }
}
