using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>Helpers shared by the disposable rules.</summary>
internal static class Disposables
{
    /// <summary>Disposable types whose <c>Dispose</c> releases nothing, so leaving it out is harmless.</summary>
    private static readonly string[] NothingToRelease =
    [
        "System.IO.MemoryStream",
        "System.IO.StringReader",
        "System.IO.StringWriter",
        "System.ComponentModel.MarshalByValueComponent", // DataTable, DataSet, DataView, DataColumn
        "System.Threading.Tasks.Task",
        "System.Threading.SemaphoreSlim", // a wait handle only once AvailableWaitHandle is read
        "System.Threading.ManualResetEventSlim", // likewise, through WaitHandle
        "System.Net.Http.ByteArrayContent", // also StringContent and FormUrlEncodedContent: a managed buffer
    ];

    /// <summary>Calls that hand the caller a new object to dispose.</summary>
    private static readonly HashSet<string> FileFactories = new(StringComparer.Ordinal)
    {
        "Open", "OpenRead", "OpenWrite", "OpenText", "OpenHandle", "Create", "CreateText", "AppendText",
    };

    private static readonly HashSet<string> DisposeMethods = new(StringComparer.Ordinal) { "Dispose", "DisposeAsync", "Close" };

    /// <summary>
    /// The type of a new object that the code creating it must dispose: <c>new X(…)</c> or <c>File.OpenRead(…)</c>,
    /// for a resolved type that implements <c>IDisposable</c> or <c>IAsyncDisposable</c> and has something to release.
    /// Null for anything else, including unresolved types.
    /// </summary>
    public static ITypeSymbol? OwnedCreation(ExpressionSyntax? expression, SemanticModel model, CancellationToken ct)
    {
        while (expression is ParenthesizedExpressionSyntax p)
        {
            expression = p.Expression;
        }

        var created = expression switch
        {
            BaseObjectCreationExpressionSyntax creation => model.GetTypeInfo(creation, ct).Type,
            InvocationExpressionSyntax invocation when model.GetSymbolInfo(invocation, ct).Symbol is IMethodSymbol { IsStatic: true } method
                && FileFactories.Contains(method.Name)
                && TypeRef.From(method.ContainingType) is { } type && type.Is("System.IO.File") => method.ReturnType,
            _ => null,
        };

        if (created is null or { TypeKind: TypeKind.Error } || !IsDisposable(created)
            || TypeRef.SelfAndBases(created).Any(t => t.IsAny(NothingToRelease)))
        {
            return null;
        }

        // A CancellationTokenSource without a timeout holds nothing until someone reads its WaitHandle.
        return expression is BaseObjectCreationExpressionSyntax { ArgumentList: null or { Arguments.Count: 0 } } && TypeRef.From(created) is { } cts
            && cts.Is("System.Threading.CancellationTokenSource")
            ? null
            : created;
    }

    /// <summary>
    /// Whether a member read or called on an object (<c>handler.CreateClient()</c>, <c>new Builder().Build()</c>,
    /// <c>reader.BaseStream</c>) gives back something else to dispose, which may now own the object.
    /// </summary>
    public static bool HandsOver(SyntaxNode receiver, SemanticModel model, CancellationToken ct)
    {
        SyntaxNode? member = receiver.Parent switch
        {
            MemberAccessExpressionSyntax access when access.Expression == receiver => access,
            ConditionalAccessExpressionSyntax conditional => conditional.WhenNotNull,
            _ => null,
        };
        if (member is MemberAccessExpressionSyntax { Parent: InvocationExpressionSyntax invocation } && invocation.Expression == member)
        {
            member = invocation;
        }

        return member is not null && model.GetTypeInfo(member, ct).Type is { TypeKind: not TypeKind.Error } type
            && IsDisposable(type) && !TypeRef.SelfAndBases(type).Any(t => t.IsAny(NothingToRelease));
    }

    public static bool IsDisposable(ITypeSymbol type) =>
        type.AllInterfaces.Append(type as INamedTypeSymbol).Any(i => i is { Name: "IDisposable" or "IAsyncDisposable" }
            && i.ContainingNamespace?.ToDisplayString() == "System");

    /// <summary>How a variable is used at one reference.</summary>
    public enum Use
    {
        /// <summary>A member is read or called on it (<c>x.Read()</c>, <c>x?.Length</c>, <c>x[0]</c>).</summary>
        Receiver,

        /// <summary><c>x.Dispose()</c>, <c>x.DisposeAsync()</c>, <c>x.Close()</c>, <c>x?.Dispose()</c>.</summary>
        Disposed,

        /// <summary>Assigned to: <c>x = …</c>.</summary>
        Assigned,

        /// <summary>Anything else (returned, passed on, stored, captured, <c>using (x)</c>): someone else may dispose it.</summary>
        Escapes,
    }

    public static Use UseAt(IdentifierNameSyntax reference)
    {
        SyntaxNode node = reference;
        if (node.Parent is MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } self && self.Name == node)
        {
            node = self; // this.field
        }

        return node.Parent switch
        {
            MemberAccessExpressionSyntax access when access.Expression == node =>
                DisposeMethods.Contains(access.Name.Identifier.ValueText) && access.Parent is InvocationExpressionSyntax ? Use.Disposed : Use.Receiver,
            ConditionalAccessExpressionSyntax conditional when conditional.Expression == node =>
                conditional.WhenNotNull is InvocationExpressionSyntax { Expression: MemberBindingExpressionSyntax binding }
                && DisposeMethods.Contains(binding.Name.Identifier.ValueText) ? Use.Disposed : Use.Receiver,
            ElementAccessExpressionSyntax element when element.Expression == node => Use.Receiver,
            AssignmentExpressionSyntax assignment when assignment.Left == node => Use.Assigned,
            _ => Use.Escapes,
        };
    }

    /// <summary>A variable that a <c>using</c> disposes when <paramref name="Scope"/> ends, in <paramref name="Function"/>.</summary>
    public sealed record UsingVariable(ISymbol Symbol, SyntaxNode Scope, SyntaxNode? Function);

    /// <summary>
    /// Variables disposed by <c>using</c>: <c>using var x = …;</c> (alive to the end of its block), <c>using (var x = …)</c> and
    /// <c>using (x)</c> on a local or parameter (alive inside the statement), with <c>await using</c> alike.
    /// </summary>
    public static IEnumerable<UsingVariable> UsingVariables(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            switch (node)
            {
                case LocalDeclarationStatementSyntax declaration when !declaration.UsingKeyword.IsKind(SyntaxKind.None) && declaration.Parent is { } block:
                    foreach (var variable in declaration.Declaration.Variables)
                    {
                        if (model.GetDeclaredSymbol(variable, ct) is ILocalSymbol local)
                        {
                            yield return new UsingVariable(local, block, AsyncCode.EnclosingFunction(declaration));
                        }
                    }

                    break;

                case UsingStatementSyntax { Declaration: { } declared } statement:
                    foreach (var variable in declared.Variables)
                    {
                        if (model.GetDeclaredSymbol(variable, ct) is ILocalSymbol local)
                        {
                            yield return new UsingVariable(local, statement.Statement, AsyncCode.EnclosingFunction(statement));
                        }
                    }

                    break;

                case UsingStatementSyntax { Expression: { } expression } statement
                    when Unwrap(expression) is IdentifierNameSyntax name && model.GetSymbolInfo(name, ct).Symbol is ILocalSymbol or IParameterSymbol:
                    yield return new UsingVariable(model.GetSymbolInfo(name, ct).Symbol!, statement.Statement, AsyncCode.EnclosingFunction(statement));
                    break;
            }
        }
    }

    /// <summary>Whether <paramref name="node"/> names <paramref name="symbol"/>.</summary>
    public static bool Names(SyntaxNode? node, ISymbol symbol, SemanticModel model, CancellationToken ct) =>
        node is IdentifierNameSyntax name && name.Identifier.ValueText == symbol.Name
        && SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(name, ct).Symbol, symbol);

    /// <summary>The expression without parentheses, casts and <c>!</c>.</summary>
    public static ExpressionSyntax Unwrap(ExpressionSyntax expression)
    {
        while (true)
        {
            switch (expression)
            {
                case ParenthesizedExpressionSyntax parenthesized:
                    expression = parenthesized.Expression;
                    break;
                case CastExpressionSyntax cast:
                    expression = cast.Expression;
                    break;
                case PostfixUnaryExpressionSyntax postfix when postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression):
                    expression = postfix.Operand;
                    break;
                default:
                    return expression;
            }
        }
    }

    public static string Display(ITypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
}
