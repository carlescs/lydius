using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>First()</c>, <c>Last()</c> and <c>ElementAt(i)</c> on arrays and lists, which an index reads directly.
/// </summary>
[LydiusRule(
    "csharp/linq-instead-of-index",
    FindingKind.Sast,
    "LINQ to read one element of a list",
    Severity.Info,
    "First(), Last() and ElementAt(i) on arrays and lists, which an index reads directly.",
    HelpUri = "https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca1826",
    Group = "Performance",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class LinqInsteadOfIndexRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        (Facts.CalledName(node), node.ArgumentList.Arguments.Count) is ("First" or "Last", 0) or ("ElementAt", 1) && Facts.IsMethodOf(Facts.Method(node, model, ct), "System.Linq.Enumerable") && Facts.Receiver(node) is { } receiver
            && Facts.TypeOf(receiver, model, ct) is { } type && (type.TypeKind == TypeKind.Array || Facts.Is(type, "System.Collections.Generic.List"))
            ? At(((MemberAccessExpressionSyntax)node.Expression).Name, "Read the element by its index: [0], [^1].")
            : null;
}
