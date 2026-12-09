using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Stack-based buffer exhaustion via <c>stackalloc</c> (CWE-121): <c>stackalloc</c> inside a loop (which
/// grows the stack frame on every iteration until the method returns) or with a length over 8,192 elements
/// or an unbounded runtime length (which throws an uncatchable <c>StackOverflowException</c>).
/// </summary>
[LydiusRule(
    "csharp/unbounded-stackalloc",
    FindingKind.Sast,
    "Unbounded stackalloc",
    Severity.Medium,
    "stackalloc inside a loop, over 8,192 elements, or with an unbounded runtime length, risking an uncatchable StackOverflowException.",
    HelpUri = "https://cwe.mitre.org/data/definitions/121.html",
    Group = "Denial of service")]
public sealed class UnboundedStackallocRule : ICSharpRule
{
    private const long MaxSafeElements = 8192;

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();
            if (node is StackAllocArrayCreationExpressionSyntax or ImplicitStackAllocArrayCreationExpressionSyntax
                && Check(node, model, ct) is { } match)
            {
                yield return match;
            }
        }
    }

    /// <summary>What is wrong with one stackalloc, if anything.</summary>
    private static RuleMatch? Check(SyntaxNode node, SemanticModel model, CancellationToken ct)
    {
        if (IsInsideLoop(node))
        {
            return new RuleMatch(
                node,
                "stackalloc inside a loop allocates on the stack every iteration without freeing until the method returns, risking a StackOverflowException (CWE-121). Hoist a fixed Span outside the loop or rent from ArrayPool<T>.Shared.");
        }

        if (node is not StackAllocArrayCreationExpressionSyntax { Type: ArrayTypeSyntax { RankSpecifiers: [
                { Sizes: [var sizeExpr and not OmittedArraySizeExpressionSyntax] }, ..] } })
        {
            return null;
        }

        if (ConstantLength(sizeExpr, model, ct) is { } constant)
        {
            return constant > MaxSafeElements
                ? new RuleMatch(
                    node,
                    $"stackalloc allocates {constant} elements on the call stack, risking a StackOverflowException (CWE-121). Allocate large buffers on the heap or via ArrayPool<T>.Shared.")
                : null;
        }

        return IsBoundedLength(sizeExpr, node, model, ct)
            ? null
            : new RuleMatch(
                node,
                "stackalloc uses an unbounded runtime length, risking a StackOverflowException that terminates the process (CWE-121). Bound the length (e.g. len <= 256 ? stackalloc … : new …) or rent from ArrayPool<T>.Shared.");
    }

    private static bool IsInsideLoop(SyntaxNode node)
    {
        for (var current = node.Parent; current is not null; current = current.Parent)
        {
            if (current is BaseMethodDeclarationSyntax or LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax)
            {
                return false;
            }

            if (current is ForStatementSyntax or ForEachStatementSyntax or ForEachVariableStatementSyntax
                or WhileStatementSyntax or DoStatementSyntax)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsBoundedLength(ExpressionSyntax sizeExpr, SyntaxNode stackallocNode, SemanticModel model, CancellationToken ct)
    {
        sizeExpr = Unwrap(sizeExpr);

        // Math.Min(n, 256) / int.Min(n, 256)
        if (IsClampedByMin(sizeExpr, model, ct))
        {
            return true;
        }

        // var clamped = Math.Min(n, 256); stackalloc byte[clamped];
        if (sizeExpr is IdentifierNameSyntax id && model.GetSymbolInfo(id, ct).Symbol is ILocalSymbol local)
        {
            var assignments = StringFlow.Assignments(local, id, model, ct).ToList();
            if (assignments.Count > 0 && assignments.All(a => IsSmallPositiveConstant(a, model, ct) || IsClampedByMin(a, model, ct)))
            {
                return true;
            }
        }

        if (UnwrapIdentifierName(sizeExpr) is not { } targetName)
        {
            return false;
        }

        for (var current = stackallocNode; current is not null and not MemberDeclarationSyntax; current = current.Parent)
        {
            if (IsInBoundedBranch(current, stackallocNode, targetName, model, ct)
                || (current is BlockSyntax block && IsGuardedEarlier(block, stackallocNode, targetName, model, ct)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The expression inside parentheses and casts.</summary>
    private static ExpressionSyntax Unwrap(ExpressionSyntax expression)
    {
        while (true)
        {
            switch (expression)
            {
                case ParenthesizedExpressionSyntax p:
                    expression = p.Expression;
                    break;
                case CastExpressionSyntax c:
                    expression = c.Expression;
                    break;
                default:
                    return expression;
            }
        }
    }

    /// <summary><c>Math.Min(n, 256)</c> or <c>int.Min(n, 256)</c>: a <c>Min</c> call with a small positive constant.</summary>
    private static bool IsClampedByMin(ExpressionSyntax expression, SemanticModel model, CancellationToken ct) =>
        expression is InvocationExpressionSyntax call
        && CallTarget.Of(call, model, ct) is { Name: "Min" }
        && call.ArgumentList.Arguments.Any(a => IsSmallPositiveConstant(a.Expression, model, ct));

    /// <summary>
    /// Whether <paramref name="current"/> is the branch of a conditional that only runs with the length bounded:
    /// <c>len &lt;= 256 ? stackalloc byte[len] : new byte[len]</c> or <c>if (len &lt;= 256) { … stackalloc byte[len] … }</c>.
    /// </summary>
    private static bool IsInBoundedBranch(SyntaxNode current, SyntaxNode stackallocNode, string targetName, SemanticModel model, CancellationToken ct)
    {
        var span = stackallocNode.Span;
        switch (current.Parent)
        {
            case ConditionalExpressionSyntax ternary:
                return (ternary.WhenTrue.Span.Contains(span) && BoundsUpper(ternary.Condition, targetName, model, ct))
                    || (ternary.WhenFalse.Span.Contains(span) && RejectsAboveBound(ternary.Condition, targetName, model, ct));

            case IfStatementSyntax ifStmt:
                return (ifStmt.Statement.Span.Contains(span) && BoundsUpper(ifStmt.Condition, targetName, model, ct))
                    || (ifStmt.Else?.Span.Contains(span) == true && RejectsAboveBound(ifStmt.Condition, targetName, model, ct));

            default:
                return false;
        }
    }

    /// <summary>
    /// <c>if (len &gt; 256) throw/return; … stackalloc byte[len];</c> or <c>ArgumentOutOfRangeException.ThrowIfGreaterThan(len, 256);</c>
    /// earlier in <paramref name="block"/>.
    /// </summary>
    private static bool IsGuardedEarlier(BlockSyntax block, SyntaxNode stackallocNode, string targetName, SemanticModel model, CancellationToken ct) =>
        block.Statements
            .TakeWhile(statement => statement.SpanStart < stackallocNode.SpanStart)
            .Any(statement => statement switch
            {
                IfStatementSyntax guard => RejectsAboveBound(guard.Condition, targetName, model, ct) && ExitsBlock(guard.Statement),
                ExpressionStatementSyntax { Expression: InvocationExpressionSyntax throwHelper } => IsThrowIfGreaterCall(throwHelper, targetName, model, ct),
                _ => false,
            });

    private static bool BoundsUpper(ExpressionSyntax condition, string variableName, SemanticModel model, CancellationToken ct)
    {
        while (condition is ParenthesizedExpressionSyntax p)
        {
            condition = p.Expression;
        }

        if (condition is BinaryExpressionSyntax { RawKind: (int)SyntaxKind.LogicalAndExpression } andExpr)
        {
            return BoundsUpper(andExpr.Left, variableName, model, ct) || BoundsUpper(andExpr.Right, variableName, model, ct);
        }

        if (condition is BinaryExpressionSyntax binary)
        {
            // len <= 256 or len < 256
            if (binary.Kind() is SyntaxKind.LessThanOrEqualExpression or SyntaxKind.LessThanExpression
                && UnwrapIdentifierName(binary.Left) == variableName
                && IsSmallPositiveConstant(binary.Right, model, ct))
            {
                return true;
            }

            // 256 >= len or 256 > len
            if (binary.Kind() is SyntaxKind.GreaterThanOrEqualExpression or SyntaxKind.GreaterThanExpression
                && UnwrapIdentifierName(binary.Right) == variableName
                && IsSmallPositiveConstant(binary.Left, model, ct))
            {
                return true;
            }
        }

        return false;
    }

    private static bool RejectsAboveBound(ExpressionSyntax condition, string variableName, SemanticModel model, CancellationToken ct)
    {
        while (condition is ParenthesizedExpressionSyntax p)
        {
            condition = p.Expression;
        }

        if (condition is BinaryExpressionSyntax { RawKind: (int)SyntaxKind.LogicalOrExpression } orExpr)
        {
            return RejectsAboveBound(orExpr.Left, variableName, model, ct) || RejectsAboveBound(orExpr.Right, variableName, model, ct);
        }

        if (condition is BinaryExpressionSyntax binary)
        {
            // len > 256 or len >= 256
            if (binary.Kind() is SyntaxKind.GreaterThanExpression or SyntaxKind.GreaterThanOrEqualExpression
                && UnwrapIdentifierName(binary.Left) == variableName
                && IsSmallPositiveConstant(binary.Right, model, ct))
            {
                return true;
            }

            // 256 < len or 256 <= len
            if (binary.Kind() is SyntaxKind.LessThanExpression or SyntaxKind.LessThanOrEqualExpression
                && UnwrapIdentifierName(binary.Right) == variableName
                && IsSmallPositiveConstant(binary.Left, model, ct))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsThrowIfGreaterCall(InvocationExpressionSyntax invocation, string variableName, SemanticModel model, CancellationToken ct) =>
        CallTarget.Of(invocation, model, ct) is { Name: "ThrowIfGreaterThan" or "ThrowIfGreaterThanOrEqual" }
        && invocation.ArgumentList.Arguments is [var valueArg, var limitArg, ..]
        && UnwrapIdentifierName(valueArg.Expression) == variableName
        && IsSmallPositiveConstant(limitArg.Expression, model, ct);

    private static string? UnwrapIdentifierName(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax or CastExpressionSyntax)
        {
            expression = expression is ParenthesizedExpressionSyntax p ? p.Expression : ((CastExpressionSyntax)expression).Expression;
        }

        return expression is IdentifierNameSyntax id ? id.Identifier.ValueText : null;
    }

    private static bool IsSmallPositiveConstant(ExpressionSyntax expression, SemanticModel model, CancellationToken ct) =>
        ConstantLength(expression, model, ct) is >= 0 and <= MaxSafeElements;

    private static long? ConstantLength(ExpressionSyntax expression, SemanticModel model, CancellationToken ct) =>
        model.GetConstantValue(expression, ct) switch
        {
            { HasValue: true, Value: int i } => i,
            { HasValue: true, Value: long l } => l,
            { HasValue: true, Value: short s } => s,
            { HasValue: true, Value: byte b } => b,
            { HasValue: true, Value: uint u } => u,
            { HasValue: true, Value: ushort us } => us,
            _ => null,
        };

    private static bool ExitsBlock(StatementSyntax statement) => statement switch
    {
        ReturnStatementSyntax or ThrowStatementSyntax => true,
        BlockSyntax { Statements: [.., ReturnStatementSyntax or ThrowStatementSyntax] } => true,
        _ => false,
    };
}
