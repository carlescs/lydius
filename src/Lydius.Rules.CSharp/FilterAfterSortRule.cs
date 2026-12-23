using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>OrderBy(…).Where(…)</c>: the elements that are left out are sorted too.
/// </summary>
[LydiusRule(
    "csharp/filter-after-sort",
    FindingKind.Sast,
    "Sorted before filtering",
    Severity.Low,
    "OrderBy(…).Where(…): the elements that are left out are sorted too.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6607",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class FilterAfterSortRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.CalledName(node) == "Where" && Facts.Previous(node) is { } previous && Facts.CalledName(previous) is "OrderBy" or "OrderByDescending" or "Order" or "OrderDescending" && Facts.IsMethodOf(Facts.Method(node, model, ct), "System.Linq.Enumerable")
            ? At(((MemberAccessExpressionSyntax)node.Expression).Name, "Filter first, so only what is left has to be sorted.")
            : null;
}
