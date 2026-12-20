using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>ReferenceEquals</c> with a value-type argument (CWE-595): the value is boxed into a new object on each call, so
/// the result is always <c>false</c>, even for the same variable. Use <c>==</c> or <c>Equals</c>. Unconstrained
/// generic arguments are left out.
/// </summary>
[LydiusRule(
    "csharp/value-type-reference-equals",
    FindingKind.Sast,
    "ReferenceEquals on a value type",
    Severity.Medium,
    "object.ReferenceEquals called with a struct, enum or other value type, which is always false.",
    HelpUri = "https://cwe.mitre.org/data/definitions/595.html",
    Group = "Reliability")]
public sealed class ValueTypeReferenceEqualsRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (Expressions.NameOf(invocation.Expression) != "ReferenceEquals"
                || model.GetSymbolInfo(invocation, ct).Symbol is not IMethodSymbol { ContainingType.SpecialType: SpecialType.System_Object })
            {
                continue;
            }

            if (invocation.ArgumentList.Arguments.FirstOrDefault(a => model.GetTypeInfo(a.Expression, ct).Type is { IsValueType: true, TypeKind: not TypeKind.TypeParameter }) is { } boxed)
            {
                yield return new RuleMatch(
                    invocation,
                    $"'{boxed.Expression}' is a value type, boxed into a new object for this call, so ReferenceEquals always returns false (CWE-595). Compare with == or Equals instead.");
            }
        }
    }
}
