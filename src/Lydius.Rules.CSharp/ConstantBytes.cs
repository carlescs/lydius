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
                return init.Expressions.Count > 0 && init.Expressions.All(e => model.GetConstantValue(e, ct).HasValue);
            case ImplicitArrayCreationExpressionSyntax { Initializer: var init }:
                return init.Expressions.Count > 0 && init.Expressions.All(e => model.GetConstantValue(e, ct).HasValue);
            case CollectionExpressionSyntax collection:
                return collection.Elements.Count > 0
                    && collection.Elements.All(e => e is ExpressionElementSyntax element && model.GetConstantValue(element.Expression, ct).HasValue);
            case LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.Utf8StringLiteralExpression):
                return true;
            case InvocationExpressionSyntax { ArgumentList.Arguments: [var only] } invocation
                when Expressions.NameOf(invocation.Expression) is "GetBytes" or "FromBase64String" or "FromHexString":
                return model.GetConstantValue(only.Expression, ct) is { HasValue: true, Value: string };
            case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "ToArray", Expression: var source } }:
                return Is(source, model, ct, depth + 1);
            case IdentifierNameSyntax or MemberAccessExpressionSyntax:
                return model.GetSymbolInfo(expression, ct).Symbol switch
                {
                    ILocalSymbol local => Initializer(local, ct) is { } value && Is(value, model, ct, depth + 1),
                    IFieldSymbol { IsReadOnly: true } or IFieldSymbol { IsConst: true } => Initializer(model.GetSymbolInfo(expression, ct).Symbol!, ct) is { } value
                        && Is(value, model.Compilation.GetSemanticModel(value.SyntaxTree), ct, depth + 1),
                    _ => false,
                };
            default:
                return false;
        }
    }

    private static ExpressionSyntax? Initializer(ISymbol symbol, CancellationToken ct) =>
        symbol.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(ct) is VariableDeclaratorSyntax { Initializer.Value: var value } ? value : null;
}
