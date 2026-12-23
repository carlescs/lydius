using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>Checks of a method's arguments, at the start of its body.</summary>
internal static class ArgumentChecks
{
    /// <summary>The argument exception a statement throws, alone or in an <c>if</c>, or its <c>ThrowIf…</c> call.</summary>
    public static SyntaxNode? In(StatementSyntax statement) => statement switch
    {
        ExpressionStatementSyntax { Expression: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access } call }
            when access.Name.Identifier.ValueText.StartsWith("ThrowIf", StringComparison.Ordinal) && IsArgumentException(access.Expression) => call,
        IfStatementSyntax branch => branch.Statement.DescendantNodesAndSelf().OfType<ThrowStatementSyntax>()
            .FirstOrDefault(t => t.Expression is ObjectCreationExpressionSyntax created && IsArgumentException(created.Type)),
        _ => null,
    };

    private static bool IsArgumentException(ExpressionSyntax type) =>
        Expressions.NameOf(type) is "ArgumentException" or "ArgumentNullException" or "ArgumentOutOfRangeException";
}
