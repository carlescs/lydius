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
    public static int Of(SyntaxNode member)
    {
        ArgumentNullException.ThrowIfNull(member);

        var complexity = 1;
        foreach (var node in member.DescendantNodes())
        {
            switch (node)
            {
                case IfStatementSyntax or WhileStatementSyntax or DoStatementSyntax or ForStatementSyntax or ForEachStatementSyntax
                    or CatchClauseSyntax or ConditionalExpressionSyntax or CaseSwitchLabelSyntax or CasePatternSwitchLabelSyntax:
                    complexity++;
                    break;
                case SwitchExpressionArmSyntax arm when arm.WhenClause is not null || arm.Pattern is not DiscardPatternSyntax:
                    complexity++;
                    break;
                case BinaryExpressionSyntax binary when binary.Kind() is SyntaxKind.LogicalAndExpression or SyntaxKind.LogicalOrExpression or SyntaxKind.CoalesceExpression:
                    complexity++;
                    break;
                case AssignmentExpressionSyntax assignment when assignment.IsKind(SyntaxKind.CoalesceAssignmentExpression):
                    complexity++;
                    break;
                case BinaryPatternSyntax pattern when pattern.Kind() is SyntaxKind.AndPattern or SyntaxKind.OrPattern:
                    complexity++;
                    break;
            }
        }

        return complexity;
    }
}
