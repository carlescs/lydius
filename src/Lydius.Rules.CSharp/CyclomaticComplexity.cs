using Lydius.Core.Findings;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// McCabe's cyclomatic complexity of a member: the number of independent paths through it, which is one plus its
/// decision points. Counted: <c>if</c>, <c>while</c>, <c>do</c>, <c>for</c>, <c>foreach</c>, each <c>case</c> label
/// and switch expression arm (not <c>default</c> or the <c>_</c> arm), <c>catch</c>, <c>?:</c>, <c>&amp;&amp;</c>,
/// <c>||</c>, <c>??</c>, <c>??=</c> and the <c>and</c>/<c>or</c> patterns. Lambdas and local functions inside the
/// member count towards it, since they are part of its paths.
/// </summary>
public static class CyclomaticComplexity
{
    /// <summary>The <see cref="ComplexityBreakdown.Calculation"/> of breakdowns made here.</summary>
    public const string Calculation = "Cyclomatic";

    public static int Of(SyntaxNode member) => Analyze(member).Complexity;

    /// <summary>Counts the base path plus every decision point in <paramref name="member"/>, in source order.</summary>
    public static ComplexityBreakdown Analyze(SyntaxNode member, int maximum = 0)
    {
        ArgumentNullException.ThrowIfNull(member);

        var points = new List<ComplexityPoint>();
        foreach (var node in member.DescendantNodes())
        {
            if (PointOf(node) is { } point)
            {
                points.Add(point);
            }
        }

        return new ComplexityBreakdown(1 + points.Count, maximum, points, Base: 1, Calculation: Calculation);
    }

    /// <summary>The decision point <paramref name="node"/> is: a branching statement, a case label or an operator.</summary>
    private static ComplexityPoint? PointOf(SyntaxNode node) => node switch
    {
        IfStatementSyntax s => Point("if", s.IfKeyword.GetLocation()),
        WhileStatementSyntax s => Point("while", s.WhileKeyword.GetLocation()),
        DoStatementSyntax s => Point("do", s.DoKeyword.GetLocation()),
        ForStatementSyntax s => Point("for", s.ForKeyword.GetLocation()),
        ForEachStatementSyntax s => Point("foreach", s.ForEachKeyword.GetLocation()),
        CatchClauseSyntax s => Point("catch", s.CatchKeyword.GetLocation()),
        CaseSwitchLabelSyntax s => Point("case", s.Keyword.GetLocation()),
        CasePatternSwitchLabelSyntax s => Point("case", s.Keyword.GetLocation()),
        _ => OperatorPointOf(node),
    };

    /// <summary>The decision point of a conditional, logical or coalescing operator, switch expression arm or pattern combinator.</summary>
    private static ComplexityPoint? OperatorPointOf(SyntaxNode node) => node switch
    {
        ConditionalExpressionSyntax s => Point("?:", s.QuestionToken.GetLocation()),
        SwitchExpressionArmSyntax arm when arm.WhenClause is not null || arm.Pattern is not DiscardPatternSyntax
            => Point("switch arm", arm.Pattern.GetLocation()),
        BinaryExpressionSyntax binary when OperatorName(binary.Kind()) is { } name => Point(name, binary.OperatorToken.GetLocation()),
        AssignmentExpressionSyntax assignment when assignment.IsKind(SyntaxKind.CoalesceAssignmentExpression)
            => Point("??=", assignment.OperatorToken.GetLocation()),
        BinaryPatternSyntax pattern when pattern.IsKind(SyntaxKind.AndPattern) => Point("and", pattern.OperatorToken.GetLocation()),
        BinaryPatternSyntax pattern when pattern.IsKind(SyntaxKind.OrPattern) => Point("or", pattern.OperatorToken.GetLocation()),
        _ => null,
    };

    private static string? OperatorName(SyntaxKind kind) => kind switch
    {
        SyntaxKind.LogicalAndExpression => "&&",
        SyntaxKind.LogicalOrExpression => "||",
        SyntaxKind.CoalesceExpression => "??",
        _ => null,
    };

    private static ComplexityPoint Point(string kind, Location location)
    {
        var pos = location.GetLineSpan().StartLinePosition;
        return new ComplexityPoint(kind, pos.Line + 1, pos.Character + 1);
    }
}
