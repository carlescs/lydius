using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>OrderBy(…).OrderBy(…)</c>: the second sorts everything again and the first is lost as a key; <c>ThenBy</c> was
/// meant.
/// </summary>
[LydiusRule(
    "csharp/repeated-order-by",
    FindingKind.Sast,
    "OrderBy after OrderBy",
    Severity.Medium,
    "OrderBy(…).OrderBy(…): the second sorts everything again and the first is lost as a key; ThenBy was meant.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3169",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class RepeatedOrderByRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.CalledName(node) is "OrderBy" or "OrderByDescending" && Facts.Previous(node) is { } previous && Facts.CalledName(previous) is "OrderBy" or "OrderByDescending" or "ThenBy" or "ThenByDescending"
            ? At(((MemberAccessExpressionSyntax)node.Expression).Name, "This sorts everything again. Use ThenBy to sort within the first order.")
            : null;
}
