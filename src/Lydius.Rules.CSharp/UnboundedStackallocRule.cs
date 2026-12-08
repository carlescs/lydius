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
    HelpUri = "https://cwe.mitre.org/data/definitions/121.html")]
public sealed class UnboundedStackallocRule : ICSharpRule
{
    private const long MaxSafeElements = 8192;

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();

            if (node is not (StackAllocArrayCreationExpressionSyntax or ImplicitStackAllocArrayCreationExpressionSyntax))
            {
                continue;
            }

            if (IsInsideLoop(node))
            {
                yield return new RuleMatch(
                    node,
                    "stackalloc inside a loop allocates on the stack every iteration without freeing until the method returns, risking a StackOverflowException (CWE-121). Hoist a fixed Span outside the loop or rent from ArrayPool<T>.Shared.");
                continue;
            }

            if (node is StackAllocArrayCreationExpressionSyntax { Type: ArrayTypeSyntax { RankSpecifiers: [
                    { Sizes: [var sizeExpr and not OmittedArraySizeExpressionSyntax] }, ..] } })
            {
                if (ConstantLength(sizeExpr, model, ct) is { } constant)
                {
                    if (constant > MaxSafeElements)
                    {
                        yield return new RuleMatch(
                            node,
                            $"stackalloc allocates {constant} elements on the call stack, risking a StackOverflowException (CWE-121). Allocate large buffers on the heap or via ArrayPool<T>.Shared.");
                    }

                    continue;
                }

                if (IsBoundedLength(sizeExpr, node, model, ct))
                {
                    continue;
                }

                yield return new RuleMatch(
                    node,
                    "stackalloc uses an unbounded runtime length, risking a StackOverflowException that terminates the process (CWE-121). Bound the length (e.g. len <= 256 ? stackalloc … : new …) or rent from ArrayPool<T>.Shared.");
            }
        }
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
        while (sizeExpr is ParenthesizedExpressionSyntax or CastExpressionSyntax)
        {
            sizeExpr = sizeExpr is ParenthesizedExpressionSyntax p ? p.Expression : ((CastExpressionSyntax)sizeExpr).Expression;
        }

        // Math.Min(n, 256) / int.Min(n, 256)
        if (sizeExpr is InvocationExpressionSyntax minCall
            && CallTarget.Of(minCall, model, ct) is { Name: "Min" }
            && minCall.ArgumentList.Arguments.Any(a => IsSmallPositiveConstant(a.Expression, model, ct)))
        {
            return true;
        }

        // var clamped = Math.Min(n, 256); stackalloc byte[clamped];
        if (sizeExpr is IdentifierNameSyntax id && model.GetSymbolInfo(id, ct).Symbol is ILocalSymbol local)
        {
            var assignments = StringFlow.Assignments(local, id, model, ct).ToList();
            if (assignments.Count > 0 && assignments.All(a =>
                IsSmallPositiveConstant(a, model, ct)
                || (a is InvocationExpressionSyntax inv && CallTarget.Of(inv, model, ct) is { Name: "Min" }
                    && inv.ArgumentList.Arguments.Any(arg => IsSmallPositiveConstant(arg.Expression, model, ct)))))
            {
                return true;
            }
        }

        var targetName = UnwrapIdentifierName(sizeExpr);
        if (targetName is null)
        {
            return false;
        }

        for (var current = stackallocNode; current is not null and not MemberDeclarationSyntax; current = current.Parent)
        {
            // len <= 256 ? stackalloc byte[len] : new byte[len]
            if (current.Parent is ConditionalExpressionSyntax ternary)
            {
                if (ternary.WhenTrue.Span.Contains(stackallocNode.Span) && BoundsUpper(ternary.Condition, targetName, model, ct))
                {
                    return true;
                }

                if (ternary.WhenFalse.Span.Contains(stackallocNode.Span) && RejectsAboveBound(ternary.Condition, targetName, model, ct))
                {
                    return true;
                }
            }

            // if (len <= 256) { ... stackalloc byte[len] ... }
            if (current.Parent is IfStatementSyntax ifStmt)
            {
                if (ifStmt.Statement.Span.Contains(stackallocNode.Span) && BoundsUpper(ifStmt.Condition, targetName, model, ct))
                {
                    return true;
                }

                if (ifStmt.Else?.Span.Contains(stackallocNode.Span) == true && RejectsAboveBound(ifStmt.Condition, targetName, model, ct))
                {
                    return true;
                }
            }

            // if (len > 256) throw/return; ... stackalloc byte[len];
            // or ArgumentOutOfRangeException.ThrowIfGreaterThan(len, 256);
            if (current is BlockSyntax block)
            {
                foreach (var statement in block.Statements)
                {
                    if (statement.SpanStart >= stackallocNode.SpanStart)
                    {
                        break;
                    }

                    if (statement is IfStatementSyntax guard
                        && RejectsAboveBound(guard.Condition, targetName, model, ct)
                        && ExitsBlock(guard.Statement))
                    {
                        return true;
                    }

                    if (statement is ExpressionStatementSyntax { Expression: InvocationExpressionSyntax throwHelper }
                        && IsThrowIfGreaterCall(throwHelper, targetName, model, ct))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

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
