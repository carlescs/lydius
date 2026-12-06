using Lydius.Core.Findings;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Analyzers.CSharp;

/// <summary>
/// McCabe's cyclomatic complexity of a member: the number of independent paths through it, which is one plus its
/// decision points. Counted: <c>if</c>, <c>while</c>, <c>do</c>, <c>for</c>, <c>foreach</c>, each <c>case</c> label
/// and switch expression arm (not <c>default</c> or the <c>_</c> arm), <c>catch</c>, <c>?:</c>, <c>&amp;&amp;</c>,
/// <c>||</c>, <c>??</c>, <c>??=</c> and the <c>and</c>/<c>or</c> patterns. Lambdas and local functions inside the
/// member count towards it, since they are part of its paths.
/// </summary>
public static class CyclomaticComplexity
{
    public static int Of(SyntaxNode member) => Analyze(member).Complexity;

    /// <summary>Counts the base path plus every decision point in <paramref name="member"/>, in source order.</summary>
    public static ComplexityBreakdown Analyze(SyntaxNode member, int maximum = 0)
    {
        ArgumentNullException.ThrowIfNull(member);

        var points = new List<ComplexityPoint>();
        foreach (var node in member.DescendantNodes())
        {
            var point = node switch
            {
                IfStatementSyntax s => Point("if", s.IfKeyword.GetLocation()),
                WhileStatementSyntax s => Point("while", s.WhileKeyword.GetLocation()),
                DoStatementSyntax s => Point("do", s.DoKeyword.GetLocation()),
                ForStatementSyntax s => Point("for", s.ForKeyword.GetLocation()),
                ForEachStatementSyntax s => Point("foreach", s.ForEachKeyword.GetLocation()),
                CatchClauseSyntax s => Point("catch", s.CatchKeyword.GetLocation()),
                ConditionalExpressionSyntax s => Point("?:", s.QuestionToken.GetLocation()),
                CaseSwitchLabelSyntax s => Point("case", s.Keyword.GetLocation()),
                CasePatternSwitchLabelSyntax s => Point("case", s.Keyword.GetLocation()),
                SwitchExpressionArmSyntax arm when arm.WhenClause is not null || arm.Pattern is not DiscardPatternSyntax
                    => Point("switch arm", arm.Pattern.GetLocation()),
                BinaryExpressionSyntax binary when binary.Kind() is SyntaxKind.LogicalAndExpression or SyntaxKind.LogicalOrExpression or SyntaxKind.CoalesceExpression
                    => Point(
                        binary.Kind() switch
                        {
                            SyntaxKind.LogicalAndExpression => "&&",
                            SyntaxKind.LogicalOrExpression => "||",
                            _ => "??",
                        },
                        binary.OperatorToken.GetLocation()),
                AssignmentExpressionSyntax assignment when assignment.IsKind(SyntaxKind.CoalesceAssignmentExpression)
                    => Point("??=", assignment.OperatorToken.GetLocation()),
                BinaryPatternSyntax pattern when pattern.Kind() is SyntaxKind.AndPattern or SyntaxKind.OrPattern
                    => Point(pattern.IsKind(SyntaxKind.AndPattern) ? "and" : "or", pattern.OperatorToken.GetLocation()),
                _ => null,
            };

            if (point is not null)
            {
                points.Add(point);
            }
        }

        return new ComplexityBreakdown(1 + points.Count, maximum, points);
    }

    private static ComplexityPoint Point(string kind, Location location)
    {
        var pos = location.GetLineSpan().StartLinePosition;
        return new ComplexityPoint(kind, pos.Line + 1, pos.Character + 1);
    }
}
