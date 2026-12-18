using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Whether a byte array is fixed in the source: an array or collection expression of constants, <c>"…"u8</c>,
/// <c>Encoding.*.GetBytes("…")</c>, <c>Convert.FromBase64String("…")</c>/<c>FromHexString("…")</c>, or a local, field or
/// property initialized with one of these. Keys, salts and IVs built this way are the same in every run and in every copy
/// of the program.
/// </summary>
internal static class ConstantBytes
{
    public static bool Is(ExpressionSyntax? expression, SemanticModel model, CancellationToken ct, int depth = 0)
    {
        if (expression is null || depth > 2)
        {
            return false;
        }

        expression = Expressions.Unwrap(expression);
        switch (expression)
        {
            case ArrayCreationExpressionSyntax { Initializer: { } init }:
                return AllConstant([.. init.Expressions], model, ct);
            case ImplicitArrayCreationExpressionSyntax { Initializer: var init }:
                return AllConstant([.. init.Expressions], model, ct);
            case CollectionExpressionSyntax collection:
                return collection.Elements.All(e => e is ExpressionElementSyntax)
                    && AllConstant([.. collection.Elements.Cast<ExpressionElementSyntax>().Select(e => e.Expression)], model, ct);
            case LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.Utf8StringLiteralExpression):
                return true;
            case InvocationExpressionSyntax { ArgumentList.Arguments: [var only] } invocation
                when Expressions.NameOf(invocation.Expression) is "GetBytes" or "FromBase64String" or "FromHexString":
                return model.GetConstantValue(only.Expression, ct) is { HasValue: true, Value: string };
            case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "ToArray", Expression: var source } }:
                return Is(source, model, ct, depth + 1);
            case IdentifierNameSyntax or MemberAccessExpressionSyntax:
                return FromVariable(expression, model, depth, ct);
            default:
                return false;
        }
    }

    private static bool AllConstant(IReadOnlyList<ExpressionSyntax> values, SemanticModel model, CancellationToken ct) =>
        values.Count > 0 && values.All(e => model.GetConstantValue(e, ct).HasValue);

    /// <summary>A local, or a readonly or const field, whose initializer is fixed.</summary>
    private static bool FromVariable(ExpressionSyntax expression, SemanticModel model, int depth, CancellationToken ct)
    {
        var symbol = model.GetSymbolInfo(expression, ct).Symbol;
        if (symbol is not (ILocalSymbol or IFieldSymbol { IsReadOnly: true } or IFieldSymbol { IsConst: true }) || Initializer(symbol, ct) is not { } value)
        {
            return false;
        }

        // A field may be declared in another file, with its own semantic model.
        var valueModel = value.SyntaxTree == expression.SyntaxTree ? model : model.Compilation.GetSemanticModel(value.SyntaxTree);
        return Is(value, valueModel, ct, depth + 1);
    }

    private static ExpressionSyntax? Initializer(ISymbol symbol, CancellationToken ct) =>
        symbol.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(ct) is VariableDeclaratorSyntax { Initializer.Value: var value } ? value : null;
}
