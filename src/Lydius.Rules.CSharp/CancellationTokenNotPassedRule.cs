using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Calls that leave out an optional <c>CancellationToken</c>, in a method that received one: the work goes on after
/// the caller gave up.
/// </summary>
[LydiusRule(
    "csharp/cancellation-token-not-passed",
    FindingKind.Sast,
    "Cancellation token not passed on",
    Severity.Low,
    "Calls that leave out an optional CancellationToken, in a method that received one: the work goes on after the caller gave up.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-8949",
    Group = "Reliability")]
public sealed class CancellationTokenNotPassedRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (Facts.Method(node, model, ct) is not { } method || node.Ancestors().FirstOrDefault(a => a is BaseMethodDeclarationSyntax or AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax) is not { } function
            || Token(function) is not { } token)
        {
            return null;
        }

        var parameter = method.Parameters.FirstOrDefault(p => IsToken(p.Type));
        var isMissing = parameter is { IsOptional: true }
            ? !node.ArgumentList.Arguments.Any(a => a.NameColon?.Name.Identifier.ValueText == parameter.Name || IsToken(Facts.TypeOf(a.Expression, model, ct)))
                && node.ArgumentList.Arguments.Count <= parameter.Ordinal
            : parameter is null && HasTokenOverload(method);
        return isMissing ? At(node, $"{method.Name} can be cancelled, but this call does not get {token}. Pass it on.") : null;
    }

    private static bool IsToken(ITypeSymbol? type) => Facts.Is(type, "System.Threading.CancellationToken");

    private static string? Token(SyntaxNode function) => (function switch
    {
        BaseMethodDeclarationSyntax method => method.ParameterList.Parameters,
        LocalFunctionStatementSyntax local => local.ParameterList.Parameters,
        ParenthesizedLambdaExpressionSyntax lambda => lambda.ParameterList.Parameters,
        _ => default,
    }).FirstOrDefault(p => p.Type is { } type && Expressions.NameOf(type) == "CancellationToken")?.Identifier.ValueText;

    /// <summary>An overload with the same parameters and a token at the end, of a method that returns a task.</summary>
    private static bool HasTokenOverload(IMethodSymbol method) =>
        method.ReturnType.Name is "Task" or "ValueTask" && method.ContainingType.GetMembers(method.Name).OfType<IMethodSymbol>().Any(o =>
            o.Parameters.Length == method.Parameters.Length + 1 && IsToken(o.Parameters[^1].Type) && o.IsStatic == method.IsStatic && o.Arity == method.Arity
            && o.DeclaredAccessibility == Accessibility.Public
            && method.Parameters.Zip(o.Parameters).All(p => SymbolEqualityComparer.Default.Equals(p.First.OriginalDefinition.Type, p.Second.OriginalDefinition.Type)));
}
