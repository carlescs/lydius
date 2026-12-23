using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>IndexOf(…) &gt; 0</c>: a match at the start is at 0, and is taken for no match.
/// </summary>
[LydiusRule(
    "csharp/index-of-positive",
    FindingKind.Sast,
    "IndexOf check that misses the first position",
    Severity.Medium,
    "IndexOf(…) > 0: a match at the start is at 0, and is taken for no match.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2692",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class IndexOfPositiveRule : CSharpNodeRule<BinaryExpressionSyntax>
{
    protected override RuleMatch? Check(BinaryExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.IsKind(SyntaxKind.GreaterThanExpression) && Expressions.IntegerConstant(node.Right, model, ct) == 0 && Expressions.Unwrap(node.Left) is InvocationExpressionSyntax call
            && Facts.CalledName(call) == "IndexOf" && Facts.Method(call, model, ct) is { ContainingNamespace: { } ns } && ns.ToDisplayString().StartsWith("System", StringComparison.Ordinal)
            ? At(node, "A match at the very start is at index 0, which this leaves out. Compare with >= 0, or use Contains.")
            : null;
}
