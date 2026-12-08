using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Whether a string expression is assembled at run time from values that are not constants:
/// interpolation, <c>+</c>, <c>string.Format/Concat/Join</c>, a <c>StringBuilder</c> with non-constant
/// appends, or a local variable assigned any of these within the same member. Parameters, fields and
/// method results on their own are not "built": their origin is unknown, and flagging them would be noise.
/// </summary>
internal static class StringFlow
{
    private const int MaxDepth = 4;

    /// <returns>How the string is built ("string interpolation", …), or null when it is not built from runtime values.</returns>
    public static string? HowBuilt(ExpressionSyntax expression, SemanticModel model, CancellationToken ct, int depth = 0)
    {
        if (depth > MaxDepth || IsConstant(expression, model, ct))
        {
            return null;
        }

        switch (expression)
        {
            case ParenthesizedExpressionSyntax p:
                return HowBuilt(p.Expression, model, ct, depth);

            case CastExpressionSyntax c:
                return HowBuilt(c.Expression, model, ct, depth);

            case ConditionalExpressionSyntax c:
                return HowBuilt(c.WhenTrue, model, ct, depth + 1) ?? HowBuilt(c.WhenFalse, model, ct, depth + 1);

            case InterpolatedStringExpressionSyntax interpolated:
                return interpolated.Contents.OfType<InterpolationSyntax>().Any(i => IsRuntimeValue(i.Expression, model, depth, ct))
                    ? "string interpolation"
                    : null;

            case BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.AddExpression):
                return IsRuntimeValue(binary.Left, model, depth, ct) || IsRuntimeValue(binary.Right, model, depth, ct)
                    ? "string concatenation"
                    : null;

            case InvocationExpressionSyntax invocation:
                return FromInvocation(invocation, model, depth, ct);

            case IdentifierNameSyntax identifier when model.GetSymbolInfo(identifier, ct).Symbol is ILocalSymbol local:
                return Assignments(local, identifier, model, ct).Select(v => HowBuilt(v, model, ct, depth + 1)).FirstOrDefault(h => h is not null);

            default:
                return null;
        }
    }

    private static string? FromInvocation(InvocationExpressionSyntax invocation, SemanticModel model, int depth, CancellationToken ct)
    {
        if (CallTarget.Of(invocation, model, ct) is not { } call)
        {
            return null;
        }

        if (call.ContainingType is { } type && type.Is("System.String") && call.Name is "Format" or "Concat" or "Join")
        {
            var values = call.Name == "Format" ? invocation.ArgumentList.Arguments.Skip(1) : invocation.ArgumentList.Arguments;
            return values.Any(a => IsRuntimeValue(a.Expression, model, depth, ct)) ? $"string.{call.Name}" : null;
        }

        // sb.ToString() where sb is a local StringBuilder with a non-constant Append/Insert.
        if (call.Name == "ToString"
            && invocation.Expression is MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax receiver }
            && model.GetSymbolInfo(receiver, ct).Symbol is ILocalSymbol builder
            && TypeRef.From(builder.Type) is { } builderType && builderType.Is("System.Text.StringBuilder")
            && BuildsRuntimeValue(builder, receiver, model, depth, ct))
        {
            return "a StringBuilder";
        }

        return null;
    }

    /// <summary>Whether the local StringBuilder <paramref name="builder"/> is given a run-time value: appended, inserted or passed to its constructor.</summary>
    private static bool BuildsRuntimeValue(ILocalSymbol builder, IdentifierNameSyntax receiver, SemanticModel model, int depth, CancellationToken ct)
    {
        var appends = Body(receiver)?.DescendantNodes().OfType<InvocationExpressionSyntax>().Where(IsAppendOrInsert) ?? [];
        foreach (var append in appends)
        {
            if (append.Expression is MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax target }
                && SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(target, ct).Symbol, builder)
                && append.ArgumentList.Arguments.Any(a => IsRuntimeValue(a.Expression, model, depth, ct)))
            {
                return true;
            }
        }

        // Constructor argument: new StringBuilder(value)
        return Assignments(builder, receiver, model, ct).OfType<BaseObjectCreationExpressionSyntax>()
            .Any(c => c.ArgumentList?.Arguments.Any(a => IsRuntimeValue(a.Expression, model, depth, ct)) == true);
    }

    private static bool IsAppendOrInsert(InvocationExpressionSyntax invocation) =>
        invocation.Expression is MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax, Name.Identifier.ValueText: var name }
        && name.StartsWith("Append", StringComparison.Ordinal)
        || invocation.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Insert" };

    /// <summary>A value that is not a compile-time constant and not a local that only ever holds constants.</summary>
    private static bool IsRuntimeValue(ExpressionSyntax expression, SemanticModel model, int depth, CancellationToken ct)
    {
        if (IsConstant(expression, model, ct))
        {
            return false;
        }

        if (expression is IdentifierNameSyntax identifier && model.GetSymbolInfo(identifier, ct).Symbol is ILocalSymbol local && depth < MaxDepth)
        {
            var values = Assignments(local, identifier, model, ct).ToList();
            return values.Count == 0 || values.Any(v => IsRuntimeValue(v, model, depth + 1, ct) || HowBuilt(v, model, ct, depth + 1) is not null);
        }

        if (expression is BinaryExpressionSyntax or InterpolatedStringExpressionSyntax or ParenthesizedExpressionSyntax)
        {
            return HowBuilt(expression, model, ct, depth + 1) is not null;
        }

        return true;
    }

    private static bool IsConstant(ExpressionSyntax expression, SemanticModel model, CancellationToken ct) =>
        model.GetConstantValue(expression, ct).HasValue
        || expression is InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.ValueText: "nameof" } };

    /// <summary>Values written to <paramref name="local"/> in its member: the initializer, <c>=</c> and <c>+=</c> (as the added value).</summary>
    internal static IEnumerable<ExpressionSyntax> Assignments(ILocalSymbol local, SyntaxNode usage, SemanticModel model, CancellationToken ct)
    {
        foreach (var reference in local.DeclaringSyntaxReferences)
        {
            if (reference.GetSyntax(ct) is VariableDeclaratorSyntax { Initializer.Value: { } initializer })
            {
                yield return initializer;
            }
        }

        if (Body(usage) is not { } body)
        {
            yield break;
        }

        foreach (var assignment in body.DescendantNodes().OfType<AssignmentExpressionSyntax>())
        {
            if (assignment.Left is IdentifierNameSyntax target
                && assignment.Kind() is SyntaxKind.SimpleAssignmentExpression or SyntaxKind.AddAssignmentExpression or SyntaxKind.CoalesceAssignmentExpression
                && SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(target, ct).Symbol, local))
            {
                yield return assignment.Right;
            }
        }
    }

    private static SyntaxNode? Body(SyntaxNode node) =>
        node.FirstAncestorOrSelf<SyntaxNode>(n => n is BaseMethodDeclarationSyntax or LocalFunctionStatementSyntax or AccessorDeclarationSyntax
            or AnonymousFunctionExpressionSyntax or GlobalStatementSyntax or CompilationUnitSyntax or PropertyDeclarationSyntax);
}
