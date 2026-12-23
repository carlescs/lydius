using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>Questions many rules ask about declarations, symbols and tests.</summary>
internal static class Facts
{
    private static readonly string[] TestAttributes =
        ["Fact", "Theory", "Test", "TestCase", "TestCaseSource", "TestMethod", "DataTestMethod"];

    private static readonly ConditionalWeakTable<SyntaxNode, Dictionary<string, int>> NamesInUse = [];

    public static bool Has(this MemberDeclarationSyntax member, SyntaxKind modifier) => member.Modifiers.Any(modifier);

    /// <summary>Whether an attribute list names one of the attributes, with or without the <c>Attribute</c> suffix.</summary>
    public static bool HasAttribute(SyntaxList<AttributeListSyntax> lists, params ReadOnlySpan<string> names) =>
        FindAttribute(lists, names) is not null;

    public static AttributeSyntax? FindAttribute(SyntaxList<AttributeListSyntax> lists, params ReadOnlySpan<string> names)
    {
        foreach (var attribute in lists.SelectMany(l => l.Attributes))
        {
            foreach (var name in names)
            {
                if (AttributeName(attribute) == name)
                {
                    return attribute;
                }
            }
        }

        return null;
    }

    /// <summary>The attribute's simple name, without the <c>Attribute</c> suffix.</summary>
    public static string AttributeName(AttributeSyntax attribute)
    {
        var name = Expressions.NameOf(attribute.Name) ?? string.Empty;
        return name.Length > 9 && name.EndsWith("Attribute", StringComparison.Ordinal) ? name[..^9] : name;
    }

    /// <summary>A test method of xUnit, NUnit or MSTest.</summary>
    public static bool IsTest(MethodDeclarationSyntax method) => HasAttribute(method.AttributeLists, TestAttributes);

    public static bool IsInTest(SyntaxNode node) => node.Ancestors().OfType<MethodDeclarationSyntax>().Any(IsTest);

    /// <summary>Whether the type, once resolved, is the framework type with this full name.</summary>
    public static bool Is(ITypeSymbol? type, string fullName) =>
        type is { TypeKind: not TypeKind.Error } && TypeRef.From(type) is { IsResolved: true } found && found.Is(fullName);

    /// <summary>Whether the type, or one it derives from or implements, is the one with this full name (by name when unresolved).</summary>
    public static bool IsOrDerives(ITypeSymbol? type, string fullName) => TypeRef.SelfAndBases(type).Any(t => t.Is(fullName));

    public static ITypeSymbol? TypeOf(ExpressionSyntax expression, SemanticModel model, CancellationToken ct) =>
        model.GetTypeInfo(expression, ct).Type;

    /// <summary>The method a call resolved to, or null.</summary>
    public static IMethodSymbol? Method(ExpressionSyntax call, SemanticModel model, CancellationToken ct) =>
        model.GetSymbolInfo(call, ct).Symbol as IMethodSymbol;

    /// <summary>Whether a call resolved to a method of this type (extension methods: the static class that declares them).</summary>
    public static bool IsMethodOf(IMethodSymbol? method, string fullTypeName) =>
        Is((method?.ReducedFrom ?? method)?.ContainingType, fullTypeName);

    /// <summary>The call that <paramref name="invocation"/> is chained on: <c>a.Where()</c> in <c>a.Where().First()</c>.</summary>
    public static InvocationExpressionSyntax? Previous(InvocationExpressionSyntax invocation) =>
        invocation.Expression is MemberAccessExpressionSyntax { Expression: InvocationExpressionSyntax previous } ? previous : null;

    public static string? CalledName(InvocationExpressionSyntax invocation) => Expressions.NameOf(invocation.Expression);

    /// <summary>What a method is called on, or null for a call without a receiver.</summary>
    public static ExpressionSyntax? Receiver(InvocationExpressionSyntax invocation) =>
        (invocation.Expression as MemberAccessExpressionSyntax)?.Expression;

    /// <summary>
    /// How often each identifier is written in a type, its declarations included: a private member named once is never
    /// used. Not reliable for partial types, whose other parts may use it.
    /// </summary>
    public static int TimesNamed(TypeDeclarationSyntax type, string name) =>
        NamesInUse.GetValue(type, static t => t.DescendantTokens()
            .Where(token => token.IsKind(SyntaxKind.IdentifierToken))
            .CountBy(token => token.ValueText, StringComparer.Ordinal)
            .ToDictionary(StringComparer.Ordinal))
            .GetValueOrDefault(name);

    /// <summary>Whether the member is private: said so, or a class member that says nothing.</summary>
    public static bool IsPrivate(MemberDeclarationSyntax member) =>
        member.Parent is ClassDeclarationSyntax or StructDeclarationSyntax or RecordDeclarationSyntax
        && !member.Modifiers.Any(m => m.Kind() is SyntaxKind.PublicKeyword or SyntaxKind.ProtectedKeyword or SyntaxKind.InternalKeyword);

    public static bool IsPartial(TypeDeclarationSyntax type) =>
        type.AncestorsAndSelf().OfType<TypeDeclarationSyntax>().Any(t => t.Modifiers.Any(SyntaxKind.PartialKeyword));

    /// <summary>Whether the identifier is written to: assigned, incremented, or passed by <c>ref</c> or <c>out</c>.</summary>
    public static bool IsWritten(ExpressionSyntax expression)
    {
        SyntaxNode target = expression.Parent is MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } self ? self : expression;
        return target.Parent switch
        {
            AssignmentExpressionSyntax assignment => assignment.Left == target,
            PrefixUnaryExpressionSyntax prefix => prefix.Kind() is SyntaxKind.PreIncrementExpression or SyntaxKind.PreDecrementExpression or SyntaxKind.AddressOfExpression,
            PostfixUnaryExpressionSyntax postfix => postfix.Kind() is SyntaxKind.PostIncrementExpression or SyntaxKind.PostDecrementExpression,
            ArgumentSyntax argument => !argument.RefKindKeyword.IsKind(SyntaxKind.None) || argument.Parent is TupleExpressionSyntax { Parent: AssignmentExpressionSyntax },
            RefExpressionSyntax => true,
            _ => false,
        };
    }

    /// <summary>The statements of a branch: a block's, or the statement itself.</summary>
    public static IReadOnlyList<StatementSyntax> Statements(StatementSyntax? statement) => statement switch
    {
        null => [],
        BlockSyntax block => block.Statements,
        _ => [statement],
    };

    /// <summary>The nodes of a function's body, without those of the functions declared in it.</summary>
    public static IEnumerable<SyntaxNode> OwnNodes(SyntaxNode body) =>
        body.DescendantNodesAndSelf(n => n == body || n is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax));
}
