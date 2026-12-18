using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Members that call themselves before anything can stop them, so every call ends in a <c>StackOverflowException</c>
/// (CWE-674): a property getter that reads the same property (<c>public int Count =&gt; Count;</c>, a typo for the
/// backing field), a setter that assigns it, and a method or local function whose first statement calls itself on the
/// same object with no condition around it. Calls through another object, or inside lambdas, are left out.
/// </summary>
[LydiusRule(
    "csharp/infinite-recursion",
    FindingKind.Sast,
    "Infinite recursion",
    Severity.High,
    "Properties that read or assign themselves and methods that call themselves unconditionally.",
    HelpUri = "https://cwe.mitre.org/data/definitions/674.html",
    Group = "Reliability")]
public sealed class InfiniteRecursionRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();
            switch (node)
            {
                case PropertyDeclarationSyntax property when model.GetDeclaredSymbol(property, ct) is { } symbol:
                    foreach (var match in PropertyRecursion(property, symbol, model, ct))
                    {
                        yield return match;
                    }

                    break;

                case MethodDeclarationSyntax method when model.GetDeclaredSymbol(method, ct) is { } symbol
                    && FirstStatement(method.Body, method.ExpressionBody) is { } first && CallsItself(first, symbol, model, ct) is { } call:
                    yield return Report(call, $"method '{symbol.Name}'");
                    break;

                case LocalFunctionStatementSyntax function when model.GetDeclaredSymbol(function, ct) is IMethodSymbol symbol
                    && FirstStatement(function.Body, function.ExpressionBody) is { } first && CallsItself(first, symbol, model, ct) is { } call:
                    yield return Report(call, $"local function '{symbol.Name}'");
                    break;
            }
        }
    }

    private static RuleMatch Report(SyntaxNode node, string what) =>
        new(node, $"The {what} calls itself before anything can stop it, so every call recurses until the stack overflows (CWE-674). Use the backing field or the base member that was meant, or add the condition that ends the recursion.");

    private static IEnumerable<RuleMatch> PropertyRecursion(PropertyDeclarationSyntax property, IPropertySymbol symbol, SemanticModel model, CancellationToken ct)
    {
        if (property.ExpressionBody is { } arrow && IsSelf(arrow.Expression, symbol, model, ct))
        {
            yield return Report(arrow.Expression, $"getter of '{symbol.Name}'");
            yield break;
        }

        foreach (var accessor in property.AccessorList?.Accessors ?? [])
        {
            if (FirstStatement(accessor.Body, accessor.ExpressionBody) is not { } first)
            {
                continue;
            }

            var target = AccessorTarget(accessor.Keyword.ValueText, first);
            if (target is not null && IsSelf(target, symbol, model, ct))
            {
                var accessorName = accessor.Keyword.ValueText == "init" ? "init accessor" : accessor.Keyword.ValueText + "ter";
                yield return Report(target, $"{accessorName} of '{symbol.Name}'");
            }
        }
    }

    /// <summary>What an accessor's first statement reads (a getter) or assigns (a setter or init accessor).</summary>
    private static ExpressionSyntax? AccessorTarget(string keyword, SyntaxNode first)
    {
        if (keyword == "get")
        {
            return first switch
            {
                ReturnStatementSyntax { Expression: { } returned } => returned,
                ExpressionSyntax expression => expression,
                _ => null,
            };
        }

        var expressionOfFirst = first is ExpressionStatementSyntax statement ? statement.Expression : first as ExpressionSyntax;
        return keyword is "set" or "init" && expressionOfFirst is AssignmentExpressionSyntax assignment && assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)
            ? assignment.Left
            : null;
    }

    /// <summary>The property itself, read on this object (<c>Count</c> or <c>this.Count</c>).</summary>
    private static bool IsSelf(ExpressionSyntax expression, IPropertySymbol property, SemanticModel model, CancellationToken ct)
    {
        expression = Expressions.Unwrap(expression);
        var onThis = expression is IdentifierNameSyntax or MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax };
        return onThis && SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(expression, ct).Symbol, property);
    }

    private static SyntaxNode? FirstStatement(BlockSyntax? body, ArrowExpressionClauseSyntax? arrow) =>
        body is not null ? body.Statements.FirstOrDefault() : arrow?.Expression;

    /// <summary>A call to <paramref name="method"/> on this object that runs whenever <paramref name="first"/> runs.</summary>
    private static InvocationExpressionSyntax? CallsItself(SyntaxNode first, IMethodSymbol method, SemanticModel model, CancellationToken ct)
    {
        var expression = first switch
        {
            ExpressionStatementSyntax statement => statement.Expression,
            ReturnStatementSyntax { Expression: { } returned } => returned,
            LocalDeclarationStatementSyntax { Declaration.Variables: [{ Initializer.Value: var value }] } => value,
            ExpressionSyntax e => e,
            _ => null,
        };
        if (expression is AwaitExpressionSyntax awaited)
        {
            expression = awaited.Expression;
        }

        if (expression is AssignmentExpressionSyntax assignment)
        {
            expression = assignment.Right;
        }

        return Expressions.Unwrap(expression ?? SyntaxFactory.IdentifierName("_")) is InvocationExpressionSyntax
        {
            Expression: IdentifierNameSyntax or GenericNameSyntax or MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax },
        } invocation
            && SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(invocation, ct).Symbol?.OriginalDefinition, method.OriginalDefinition)
            ? invocation
            : null;
    }
}
