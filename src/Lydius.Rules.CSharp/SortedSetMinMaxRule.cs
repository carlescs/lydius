using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>Min()</c> and <c>Max()</c> on a <c>SortedSet&lt;T&gt;</c> go through every element; its <c>Min</c> and
/// <c>Max</c> properties do not.
/// </summary>
[LydiusRule(
    "csharp/sorted-set-min-max",
    FindingKind.Sast,
    "LINQ Min or Max on a sorted set",
    Severity.Low,
    "Min() and Max() on a SortedSet<T> go through every element; its Min and Max properties do not.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6609",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class SortedSetMinMaxRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.ArgumentList.Arguments.Count == 0 && Facts.CalledName(node) is "Min" or "Max" && Facts.Receiver(node) is { } receiver && Facts.TypeOf(receiver, model, ct)?.Name is "SortedSet" or "ImmutableSortedSet"
            ? At(node, $"Use the property {Facts.CalledName(node)}, without parentheses, which does not go through the set.")
            : null;
}
