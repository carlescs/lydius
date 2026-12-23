using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>Include</c> before <c>Select</c>, <c>GroupBy</c>, <c>Count</c>, <c>Any</c> or <c>Sum</c>: the result is not the
/// entity, so nothing is loaded.
/// </summary>
[LydiusRule(
    "csharp/ignored-include",
    FindingKind.Sast,
    "Include that the query drops",
    Severity.Low,
    "Include before Select, GroupBy, Count, Any or Sum: the result is not the entity, so nothing is loaded.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-9022",
    Group = "Entity Framework",
    IsCodeSmell = true)]
public sealed class IgnoredIncludeRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.CalledName(node) is "Select" or "GroupBy" or "Count" or "CountAsync" or "Any" or "AnyAsync" or "LongCount" or "LongCountAsync" or "Sum" or "SumAsync" && !(node.ArgumentList.Arguments is [{ Expression: SimpleLambdaExpressionSyntax { Parameter.Identifier.ValueText: var name } lambda }] && lambda.Body.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Any(i => i.Identifier.ValueText == name && i.Parent is not MemberAccessExpressionSyntax)) && Included(node) is { } include ? At(include, "The result is not the entity, so nothing is loaded. Remove the Include.") : null;

    private static InvocationExpressionSyntax? Included(InvocationExpressionSyntax call)
    {
        for (var before = Facts.Receiver(call) as InvocationExpressionSyntax; before is not null; before = Facts.Receiver(before) as InvocationExpressionSyntax)
        {
            if (Facts.CalledName(before) == "Include" && before.ArgumentList.Arguments.Count == 1)
            {
                return before;
            }

            if (Facts.CalledName(before) is not ("Where" or "OrderBy" or "OrderByDescending" or "ThenBy" or "ThenByDescending" or "ThenInclude" or "AsNoTracking" or "AsSplitQuery" or "Take" or "Skip"))
            {
                return null;
            }
        }

        return null;
    }
}
