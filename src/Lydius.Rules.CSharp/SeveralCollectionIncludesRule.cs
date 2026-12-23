using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Two <c>Include</c> calls for collections in a query without <c>AsSplitQuery</c>: the database sends every row of
/// one for every row of the other.
/// </summary>
[LydiusRule(
    "csharp/several-collection-includes",
    FindingKind.Sast,
    "Several collections joined in one query",
    Severity.Low,
    "Two Include calls for collections in a query without AsSplitQuery: the database sends every row of one for every row of the other.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-8733",
    Group = "Entity Framework",
    IsCodeSmell = true)]
public sealed class SeveralCollectionIncludesRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (Facts.CalledName(node) != "Include" || node.Parent?.Parent is InvocationExpressionSyntax outer && Facts.CalledName(outer) is "Include" or "ThenInclude")
        {
            return null;
        }

        var calls = new List<InvocationExpressionSyntax>();
        for (var call = node; call is not null; call = Facts.Receiver(call) as InvocationExpressionSyntax)
        {
            calls.Add(call);
        }

        var chain = node.Ancestors().TakeWhile(a => a is MemberAccessExpressionSyntax or InvocationExpressionSyntax or AwaitExpressionSyntax).OfType<InvocationExpressionSyntax>();
        return !calls.Concat(chain).Any(c => Facts.CalledName(c) is "AsSplitQuery" or "AsSingleQuery") && calls.Count(c => Facts.CalledName(c) == "Include" && c.ArgumentList.Arguments is [{ Expression: SimpleLambdaExpressionSyntax { Body: MemberAccessExpressionSyntax member } }] && IsCollection(member, model, ct)) > 1
            ? At(node, "The database sends every row of one for every row of the other. Add AsSplitQuery().") : null;
    }

    private static bool IsCollection(MemberAccessExpressionSyntax member, SemanticModel model, CancellationToken ct) => model.GetTypeInfo(member, ct).Type is INamedTypeSymbol { IsGenericType: true, Name: "List" or "ICollection" or "IList" or "HashSet" or "ISet" or "IEnumerable" or "Collection" or "IReadOnlyCollection" or "IReadOnlyList" };
}
