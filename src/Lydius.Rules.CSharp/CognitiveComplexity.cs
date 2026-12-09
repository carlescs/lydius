using Lydius.Core.Findings;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Cognitive complexity of a member (SonarSource definition): measures how difficult control flow is to understand.
/// Starts at 0 and increments for breaks in linear flow (<c>if</c>, <c>else if</c>, <c>else</c>, <c>switch</c>, loops,
/// <c>catch</c>, <c>?:</c>, <c>goto</c>, sequences of <c>&amp;&amp;</c>/<c>||</c> or <c>and</c>/<c>or</c>, and direct
/// recursion). Nested control-flow constructs add a nesting penalty (+nesting level); lambdas and local functions add
/// nesting without incrementing on their own.
/// </summary>
public static class CognitiveComplexity
{
    /// <summary>The <see cref="ComplexityBreakdown.Calculation"/> of breakdowns made here.</summary>
    public const string Calculation = "Cognitive";

    public static int Of(SyntaxNode member, SemanticModel? model = null) => Analyze(member, model: model).Complexity;

    /// <summary>Collects every cognitive complexity increment in <paramref name="member"/>, in source order.</summary>
    public static ComplexityBreakdown Analyze(SyntaxNode member, int maximum = 0, SemanticModel? model = null)
    {
        ArgumentNullException.ThrowIfNull(member);

        var points = new Walker(member, model).Collect();
        return new ComplexityBreakdown(points.Sum(p => p.Weight), maximum, points, Base: 0, Calculation: Calculation);
    }

    private sealed class Walker(SyntaxNode member, SemanticModel? model)
    {
        private readonly ISymbol? targetSymbol = model?.GetDeclaredSymbol(member)?.OriginalDefinition;
        private readonly List<ComplexityPoint> points = [];

        public List<ComplexityPoint> Collect()
        {
            VisitChildren(member, nesting: 0);
            return points;
        }

        private void Visit(SyntaxNode node, int nesting)
        {
            if (TryVisitBranch(node, nesting) || TryVisitLoop(node, nesting) || TryVisitExpression(node, nesting))
            {
                return;
            }

            VisitChildren(node, nesting);
        }

        private bool TryVisitBranch(SyntaxNode node, int nesting)
        {
            switch (node)
            {
                case IfStatementSyntax ifStmt:
                    VisitIf(ifStmt, nesting);
                    return true;
                case ElseClauseSyntax elseClause:
                    VisitElse(elseClause, nesting);
                    return true;
                case SwitchStatementSyntax switchStmt:
                    VisitSwitchStatement(switchStmt, nesting);
                    return true;
                case SwitchExpressionSyntax switchExpr:
                    VisitSwitchExpression(switchExpr, nesting);
                    return true;
                case CatchClauseSyntax catchClause:
                    VisitCatch(catchClause, nesting);
                    return true;
                case GotoStatementSyntax gotoStmt:
                    AddPoint("goto", gotoStmt.GotoKeyword.GetLocation(), 1);
                    VisitChildren(gotoStmt, nesting);
                    return true;
                default:
                    return false;
            }
        }

        private bool TryVisitLoop(SyntaxNode node, int nesting)
        {
            switch (node)
            {
                case WhileStatementSyntax whileStmt:
                    AddPoint("while", whileStmt.WhileKeyword.GetLocation(), 1 + nesting);
                    Visit(whileStmt.Condition, nesting);
                    Visit(whileStmt.Statement, nesting + 1);
                    return true;
                case DoStatementSyntax doStmt:
                    AddPoint("do", doStmt.DoKeyword.GetLocation(), 1 + nesting);
                    Visit(doStmt.Statement, nesting + 1);
                    Visit(doStmt.Condition, nesting);
                    return true;
                case ForStatementSyntax forStmt:
                    VisitFor(forStmt, nesting);
                    return true;
                case CommonForEachStatementSyntax forEachStmt:
                    AddPoint("foreach", forEachStmt.ForEachKeyword.GetLocation(), 1 + nesting);
                    Visit(forEachStmt.Expression, nesting);
                    Visit(forEachStmt.Statement, nesting + 1);
                    return true;
                default:
                    return false;
            }
        }

        private bool TryVisitExpression(SyntaxNode node, int nesting)
        {
            switch (node)
            {
                case ConditionalExpressionSyntax condExpr:
                    AddPoint("?:", condExpr.QuestionToken.GetLocation(), 1 + nesting);
                    Visit(condExpr.Condition, nesting);
                    Visit(condExpr.WhenTrue, nesting + 1);
                    Visit(condExpr.WhenFalse, nesting + 1);
                    return true;
                case BinaryExpressionSyntax bin when IsLogicalOperator(bin.Kind()):
                    SyntaxKind? prevOp = null;
                    VisitLogicalChain(bin, nesting, ref prevOp);
                    return true;
                case BinaryPatternSyntax pat when IsLogicalPattern(pat.Kind()):
                    SyntaxKind? prevPattern = null;
                    VisitPatternChain(pat, nesting, ref prevPattern);
                    return true;
                case SimpleLambdaExpressionSyntax or ParenthesizedLambdaExpressionSyntax or AnonymousMethodExpressionSyntax or LocalFunctionStatementSyntax:
                    VisitChildren(node, nesting + 1);
                    return true;
                case InvocationExpressionSyntax inv:
                    VisitInvocation(inv, nesting);
                    return true;
                default:
                    return false;
            }
        }

        private void VisitIf(IfStatementSyntax ifStmt, int nesting)
        {
            if (ifStmt.Parent is ElseClauseSyntax elseParent)
            {
                AddPoint("else if", elseParent.ElseKeyword.GetLocation(), 1);
            }
            else
            {
                AddPoint("if", ifStmt.IfKeyword.GetLocation(), 1 + nesting);
            }

            Visit(ifStmt.Condition, nesting);
            Visit(ifStmt.Statement, nesting + 1);
            if (ifStmt.Else is not null)
            {
                Visit(ifStmt.Else, nesting);
            }
        }

        private void VisitElse(ElseClauseSyntax elseClause, int nesting)
        {
            if (elseClause.Statement is IfStatementSyntax)
            {
                Visit(elseClause.Statement, nesting);
                return;
            }

            AddPoint("else", elseClause.ElseKeyword.GetLocation(), 1);
            Visit(elseClause.Statement, nesting + 1);
        }

        private void VisitFor(ForStatementSyntax forStmt, int nesting)
        {
            AddPoint("for", forStmt.ForKeyword.GetLocation(), 1 + nesting);
            if (forStmt.Declaration is not null)
            {
                Visit(forStmt.Declaration, nesting);
            }

            foreach (var init in forStmt.Initializers)
            {
                Visit(init, nesting);
            }

            if (forStmt.Condition is not null)
            {
                Visit(forStmt.Condition, nesting);
            }

            foreach (var inc in forStmt.Incrementors)
            {
                Visit(inc, nesting);
            }

            Visit(forStmt.Statement, nesting + 1);
        }

        private void VisitSwitchStatement(SwitchStatementSyntax switchStmt, int nesting)
        {
            AddPoint("switch", switchStmt.SwitchKeyword.GetLocation(), 1 + nesting);
            Visit(switchStmt.Expression, nesting);
            foreach (var section in switchStmt.Sections)
            {
                Visit(section, nesting + 1);
            }
        }

        private void VisitSwitchExpression(SwitchExpressionSyntax switchExpr, int nesting)
        {
            AddPoint("switch", switchExpr.SwitchKeyword.GetLocation(), 1 + nesting);
            Visit(switchExpr.GoverningExpression, nesting);
            foreach (var arm in switchExpr.Arms)
            {
                Visit(arm, nesting + 1);
            }
        }

        private void VisitCatch(CatchClauseSyntax catchClause, int nesting)
        {
            AddPoint("catch", catchClause.CatchKeyword.GetLocation(), 1 + nesting);
            if (catchClause.Filter is not null)
            {
                Visit(catchClause.Filter, nesting);
            }

            Visit(catchClause.Block, nesting + 1);
        }

        private void VisitInvocation(InvocationExpressionSyntax inv, int nesting)
        {
            if (IsDirectRecursion(inv))
            {
                AddPoint("recursion", InvokedLocation(inv), 1);
            }

            VisitChildren(inv, nesting);
        }

        private void VisitChildren(SyntaxNode node, int nesting)
        {
            foreach (var child in node.ChildNodes())
            {
                Visit(child, nesting);
            }
        }

        private void VisitLogicalChain(ExpressionSyntax expr, int nesting, ref SyntaxKind? previousOp)
        {
            switch (expr)
            {
                case ParenthesizedExpressionSyntax paren:
                    VisitLogicalChain(paren.Expression, nesting, ref previousOp);
                    break;
                case BinaryExpressionSyntax bin when IsLogicalOperator(bin.Kind()):
                    VisitLogicalChain(bin.Left, nesting, ref previousOp);
                    var op = bin.Kind();
                    if (op != previousOp)
                    {
                        AddPoint(op == SyntaxKind.LogicalAndExpression ? "&&" : "||", bin.OperatorToken.GetLocation(), 1);
                        previousOp = op;
                    }

                    VisitLogicalChain(bin.Right, nesting, ref previousOp);
                    break;
                default:
                    Visit(expr, nesting);
                    break;
            }
        }

        private void VisitPatternChain(PatternSyntax pattern, int nesting, ref SyntaxKind? previousOp)
        {
            switch (pattern)
            {
                case ParenthesizedPatternSyntax paren:
                    VisitPatternChain(paren.Pattern, nesting, ref previousOp);
                    break;
                case BinaryPatternSyntax bin when IsLogicalPattern(bin.Kind()):
                    VisitPatternChain(bin.Left, nesting, ref previousOp);
                    var op = bin.Kind();
                    if (op != previousOp)
                    {
                        AddPoint(op == SyntaxKind.AndPattern ? "and" : "or", bin.OperatorToken.GetLocation(), 1);
                        previousOp = op;
                    }

                    VisitPatternChain(bin.Right, nesting, ref previousOp);
                    break;
                default:
                    Visit(pattern, nesting);
                    break;
            }
        }

        private bool IsDirectRecursion(InvocationExpressionSyntax inv)
        {
            if (model is not null && targetSymbol is not null)
            {
                var invoked = model.GetSymbolInfo(inv).Symbol?.OriginalDefinition;
                return invoked is not null && SymbolEqualityComparer.Default.Equals(invoked, targetSymbol);
            }

            if (member is MethodDeclarationSyntax method)
            {
                var name = inv.Expression switch
                {
                    IdentifierNameSyntax id => id.Identifier.ValueText,
                    MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax, Name: IdentifierNameSyntax id } => id.Identifier.ValueText,
                    _ => null,
                };
                return name == method.Identifier.ValueText
                    && inv.ArgumentList.Arguments.Count == method.ParameterList.Parameters.Count;
            }

            return false;
        }

        private void AddPoint(string kind, Location location, int weight)
        {
            var pos = location.GetLineSpan().StartLinePosition;
            points.Add(new ComplexityPoint(kind, pos.Line + 1, pos.Character + 1, weight));
        }
    }

    private static bool IsLogicalOperator(SyntaxKind kind) =>
        kind is SyntaxKind.LogicalAndExpression or SyntaxKind.LogicalOrExpression;

    private static bool IsLogicalPattern(SyntaxKind kind) =>
        kind is SyntaxKind.AndPattern or SyntaxKind.OrPattern;

    private static Location InvokedLocation(InvocationExpressionSyntax inv) => inv.Expression switch
    {
        MemberAccessExpressionSyntax ma => ma.Name.GetLocation(),
        _ => inv.Expression.GetLocation(),
    };
}
