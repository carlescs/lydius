using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Overrides of <c>Dispose(bool)</c>, <c>Dispose()</c>, <c>DisposeAsync()</c> or <c>DisposeAsyncCore()</c> that never
/// call the base class's version (<c>base.Dispose(disposing)</c>), so whatever the base class holds (a stream's
/// buffer and handle, a component's resources) is never released.
/// <para>
/// A call to any <c>base.Dispose…</c> or <c>base.Close</c> method counts, wherever it is in the body (also in a
/// <c>finally</c>). Overrides of an abstract method, or of a base method declared in the same compilation with an empty
/// body, are not reported: there is nothing to call.
/// </para>
/// </summary>
[LydiusRule(
    "csharp/missing-base-dispose",
    FindingKind.Sast,
    "Dispose override skips base",
    Severity.Low,
    "Overrides of Dispose(bool), Dispose, DisposeAsync or DisposeAsyncCore that never call the base class's version, so its resources leak.",
    HelpUri = "https://cwe.mitre.org/data/definitions/404.html",
    Group = "Reliability")]
public sealed class MissingBaseDisposeRule : ICSharpRule
{
    private static readonly HashSet<string> DisposeMethods = new(StringComparer.Ordinal) { "Dispose", "DisposeAsync", "DisposeAsyncCore" };

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var method in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
        {
            if (!method.Modifiers.Any(SyntaxKind.OverrideKeyword) || !DisposeMethods.Contains(method.Identifier.ValueText)
                || ((SyntaxNode?)method.Body ?? method.ExpressionBody) is not { } body
                || model.GetDeclaredSymbol(method, ct) is not { OverriddenMethod: { IsAbstract: false } overridden }
                || NothingToCall(overridden, ct)
                || CallsBase(body))
            {
                continue;
            }

            yield return new RuleMatch(method.ParameterList,
                $"'{method.Identifier.ValueText}' overrides {overridden.ContainingType.Name}.{overridden.Name} without calling base.{overridden.Name}, so what the base class holds is never released (CWE-404). Call base.{overridden.Name}({string.Join(", ", method.ParameterList.Parameters.Select(p => p.Identifier.ValueText))}), in a finally block if the rest may throw.");
        }
    }

    private static bool CallsBase(SyntaxNode body) =>
        body.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>().Any(invocation =>
            invocation.Expression is MemberAccessExpressionSyntax { Expression: BaseExpressionSyntax, Name.Identifier.ValueText: var name }
            && (name.StartsWith("Dispose", StringComparison.Ordinal) || name == "Close"));

    /// <summary>A base method in source whose body is empty: <c>protected virtual void Dispose(bool disposing) { }</c>.</summary>
    private static bool NothingToCall(IMethodSymbol overridden, CancellationToken ct) =>
        overridden.DeclaringSyntaxReferences.Length > 0
        && overridden.DeclaringSyntaxReferences.All(r => r.GetSyntax(ct) is MethodDeclarationSyntax { Body.Statements.Count: 0, ExpressionBody: null });
}
