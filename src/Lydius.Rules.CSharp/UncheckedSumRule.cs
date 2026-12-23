using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// LINQ's <c>Sum</c> inside <c>unchecked</c>: it always checks for overflow, so it throws all the same.
/// </summary>
[LydiusRule(
    "csharp/unchecked-sum",
    FindingKind.Sast,
    "Sum in an unchecked block",
    Severity.Low,
    "LINQ's Sum inside unchecked: it always checks for overflow, so it throws all the same.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2291",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class UncheckedSumRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.CalledName(node) == "Sum" && Facts.IsMethodOf(Facts.Method(node, model, ct), "System.Linq.Enumerable") && node.Ancestors().Any(a => a.Kind() is SyntaxKind.UncheckedStatement or SyntaxKind.UncheckedExpression)
            ? At(node, "Sum checks for overflow itself, even here, and throws. Catch the exception, or add in a loop.")
            : null;
}
