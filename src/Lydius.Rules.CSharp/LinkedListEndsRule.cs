using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>First()</c> and <c>Last()</c> on a <c>LinkedList&lt;T&gt;</c>: its <c>First</c> and <c>Last</c> properties
/// answer at once, while LINQ's <c>Last()</c> goes through the list.
/// </summary>
[LydiusRule(
    "csharp/linked-list-ends",
    FindingKind.Sast,
    "LINQ for the ends of a linked list",
    Severity.Info,
    "First() and Last() on a LinkedList<T>: its First and Last properties answer at once, while LINQ's Last() goes through the list.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6613",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class LinkedListEndsRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.ArgumentList.Arguments.Count == 0 && Facts.CalledName(node) is "First" or "Last" && Facts.Receiver(node) is { } receiver && Facts.TypeOf(receiver, model, ct)?.Name == "LinkedList"
            ? At(node, $"Use the property {Facts.CalledName(node)}, whose node holds the value.")
            : null;
}
