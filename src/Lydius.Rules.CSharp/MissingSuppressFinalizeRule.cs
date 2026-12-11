using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>Dispose()</c> and <c>DisposeAsync()</c> methods of classes with a finalizer (their own or a base class's) that do not
/// call <c>GC.SuppressFinalize(this)</c>. The finalizer then still runs after the object was disposed: it releases
/// the same resources a second time (a handle closed twice may close someone else's), and every disposed object
/// survives a garbage collection to wait in the finalizer queue.
/// <para>
/// A call made by the method itself or by a method of the same class it calls (<c>Dispose() =&gt; Dispose(true);</c> with the
/// call in <c>Dispose(bool)</c>) counts. Overrides are not reported: the base class's method is the one to call it.
/// </para>
/// </summary>
[LydiusRule(
    "csharp/missing-suppress-finalize",
    FindingKind.Sast,
    "Dispose leaves finalizer on",
    Severity.Low,
    "Dispose and DisposeAsync methods of classes with a finalizer that do not call GC.SuppressFinalize, so the finalizer releases the resources again.",
    HelpUri = "https://cwe.mitre.org/data/definitions/675.html",
    Group = "Reliability")]
public sealed class MissingSuppressFinalizeRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var method in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
        {
            if (method.Identifier.ValueText is not ("Dispose" or "DisposeAsync") || method.ParameterList.Parameters.Count > 0
                || method.Modifiers.Any(SyntaxKind.OverrideKeyword) || method.Modifiers.Any(SyntaxKind.StaticKeyword)
                || ((SyntaxNode?)method.Body ?? method.ExpressionBody) is not { } body
                || model.GetDeclaredSymbol(method, ct) is not { ContainingType: { } type }
                || Finalizer(type) is not { } finalizer
                || Suppresses(body, type, model, ct))
            {
                continue;
            }

            var owner = SymbolEqualityComparer.Default.Equals(finalizer, type) ? $"{type.Name} has a finalizer" : $"{type.Name} inherits a finalizer from {finalizer.Name}";
            yield return new RuleMatch(method.ParameterList,
                $"{owner}, but '{method.Identifier.ValueText}' does not call GC.SuppressFinalize(this), so the finalizer still runs after disposal and releases the same resources again (CWE-675). Call GC.SuppressFinalize(this) once disposal is done.");
        }
    }

    /// <summary>The class (this one or a base, not <c>object</c>) that declares a finalizer.</summary>
    private static INamedTypeSymbol? Finalizer(INamedTypeSymbol type)
    {
        for (var current = type; current is not null && current.SpecialType != SpecialType.System_Object; current = current.BaseType)
        {
            if (current.GetMembers(WellKnownMemberNames.DestructorName).Any(m => m is IMethodSymbol { MethodKind: MethodKind.Destructor }))
            {
                return current;
            }
        }

        return null;
    }

    /// <summary>Whether <paramref name="body"/> calls <c>GC.SuppressFinalize</c>, itself or through a method of the same class.</summary>
    private static bool Suppresses(SyntaxNode body, INamedTypeSymbol type, SemanticModel model, CancellationToken ct)
    {
        foreach (var invocation in body.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>())
        {
            if (CallsSuppressFinalize(invocation))
            {
                return true;
            }

            if (model.GetSymbolInfo(invocation, ct).Symbol is IMethodSymbol callee
                && SymbolEqualityComparer.Default.Equals(callee.ContainingType, type)
                && callee.DeclaringSyntaxReferences.Any(r => r.GetSyntax(ct).DescendantNodes().OfType<InvocationExpressionSyntax>().Any(CallsSuppressFinalize)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool CallsSuppressFinalize(InvocationExpressionSyntax invocation) =>
        invocation.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "SuppressFinalize" };
}
