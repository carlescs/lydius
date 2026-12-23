using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Lambdas given to <c>GetOrAdd</c> and <c>AddOrUpdate</c> that use the variable passed as the key: the lambda gets
/// the key as its parameter, without an allocation.
/// </summary>
[LydiusRule(
    "csharp/captured-dictionary-key",
    FindingKind.Sast,
    "Key captured by a ConcurrentDictionary callback",
    Severity.Info,
    "Lambdas given to GetOrAdd and AddOrUpdate that use the variable passed as the key: the lambda gets the key as its parameter, without an allocation.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6612",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class CapturedDictionaryKeyRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (Facts.CalledName(node) is not ("GetOrAdd" or "AddOrUpdate") || node.ArgumentList.Arguments.FirstOrDefault()?.Expression is not IdentifierNameSyntax key
            || Facts.Method(node, model, ct)?.ContainingType.Name != "ConcurrentDictionary")
        {
            return null;
        }

        var captured = node.ArgumentList.Arguments.Skip(1).Select(a => a.Expression).OfType<LambdaExpressionSyntax>()
            .SelectMany(l => l.Body.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>()).FirstOrDefault(i => i.Identifier.ValueText == key.Identifier.ValueText && SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(i, ct).Symbol, model.GetSymbolInfo(key, ct).Symbol));
        return captured is not null ? At(captured, "Use the lambda's own parameter, so it captures nothing and is created once.") : null;
    }
}
