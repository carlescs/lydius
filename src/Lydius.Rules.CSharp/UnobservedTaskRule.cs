using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// A call that returns a <c>Task</c> or <c>ValueTask</c> used as a statement (or as the body of a void method or
/// lambda: <c>void Start() => SaveAsync();</c>), neither awaited nor kept: the caller goes
/// on before the work is done, and an exception it throws is lost. The compiler warns about this only inside async
/// methods (CS4014); this rule also covers synchronous ones. A <c>ValueTask</c> must be consumed exactly once.
/// <para>
/// Fire-and-forget on purpose stays possible, and visible: <c>_ = DoAsync();</c> is not reported, nor is a chain
/// ending in <c>ContinueWith</c>, which observes the outcome.
/// </para>
/// </summary>
[LydiusRule(
    "csharp/unobserved-task",
    FindingKind.Sast,
    "Unobserved task",
    Severity.Low,
    "Calls returning a Task or ValueTask used as a statement, neither awaited nor kept, so their exceptions are lost.",
    HelpUri = "https://cwe.mitre.org/data/definitions/391.html",
    Group = "Reliability")]
public sealed class UnobservedTaskRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            var dropped = node switch
            {
                ExpressionStatementSyntax statement => statement.Expression,
                // void Start() => SaveAsync(); and Action a = () => SaveAsync();
                ArrowExpressionClauseSyntax arrow when ReturnsVoid(arrow.Parent, model, ct) => arrow.Expression,
                AnonymousFunctionExpressionSyntax { ExpressionBody: { } body } lambda when !lambda.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword)
                    && model.GetSymbolInfo(lambda, ct).Symbol is IMethodSymbol { ReturnsVoid: true } => body,
                _ => null,
            };

            var expression = dropped;
            if (expression is ConditionalAccessExpressionSyntax conditional)
            {
                expression = conditional.WhenNotNull;
            }

            if (expression is not InvocationExpressionSyntax invocation
                || Name(invocation) is "ContinueWith"
                || !AsyncCode.IsAwaitable(model.GetTypeInfo(dropped!, ct).Type))
            {
                continue;
            }

            var awaitable = model.GetTypeInfo(dropped!, ct).Type!.Name.Contains("ValueTask", StringComparison.Ordinal) ? "ValueTask" : "Task";
            var hint = AsyncCode.InAsyncFunction(node) ? "Await it" : "Await it (making the caller async)";
            yield return new RuleMatch(dropped!,
                $"The {awaitable} returned by '{Name(invocation)}' is neither awaited nor kept, so the caller does not wait for it and an exception it throws is lost (CWE-391). {hint}, or write '_ = …' when running it in the background is intended.");
        }
    }

    /// <summary>A non-async method, local function or accessor that returns void, whose arrow body is therefore dropped.</summary>
    private static bool ReturnsVoid(SyntaxNode? member, SemanticModel model, CancellationToken ct) => member switch
    {
        MethodDeclarationSyntax m => !m.Modifiers.Any(SyntaxKind.AsyncKeyword) && model.GetDeclaredSymbol(m, ct) is { ReturnsVoid: true },
        LocalFunctionStatementSyntax l => !l.Modifiers.Any(SyntaxKind.AsyncKeyword) && model.GetDeclaredSymbol(l, ct) is IMethodSymbol { ReturnsVoid: true },
        AccessorDeclarationSyntax a => model.GetDeclaredSymbol(a, ct) is { ReturnsVoid: true },
        _ => false,
    };

    private static string? Name(InvocationExpressionSyntax invocation) => invocation.Expression switch
    {
        MemberAccessExpressionSyntax m => m.Name.Identifier.ValueText,
        MemberBindingExpressionSyntax b => b.Name.Identifier.ValueText,
        IdentifierNameSyntax id => id.Identifier.ValueText,
        GenericNameSyntax g => g.Identifier.ValueText,
        _ => null,
    };
}
