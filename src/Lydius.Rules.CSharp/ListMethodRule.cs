using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>FirstOrDefault(…)</c>, <c>Any(…)</c> and <c>All(…)</c> on a <c>List&lt;T&gt;</c>: <c>Find</c>, <c>Exists</c>
/// and <c>TrueForAll</c> do it without an enumerator.
/// </summary>
[LydiusRule(
    "csharp/list-method",
    FindingKind.Sast,
    "LINQ where the list has its own method",
    Severity.Info,
    "FirstOrDefault(…), Any(…) and All(…) on a List<T>: Find, Exists and TrueForAll do it without an enumerator.",
    HelpUri = "https://learn.microsoft.com/dotnet/api/system.collections.generic.list-1",
    Group = "Performance",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ListMethodRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.ArgumentList.Arguments.Count == 1 && Own(Facts.CalledName(node)) is { } own && Facts.Receiver(node) is { } receiver && Facts.Is(Facts.TypeOf(receiver, model, ct), "System.Collections.Generic.List")
            && Facts.IsMethodOf(Facts.Method(node, model, ct), "System.Linq.Enumerable")
            ? At(((MemberAccessExpressionSyntax)node.Expression).Name, $"List<T>.{own} does this without an enumerator.")
            : null;

    private static string? Own(string? name) => name switch { "FirstOrDefault" => "Find", "Any" => "Exists", "All" => "TrueForAll", _ => null };
}
