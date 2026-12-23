using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>ToCharArray()</c>, <c>ToArray()</c> and <c>ToList()</c> called on a string or an array only to iterate it with
/// <c>foreach</c>.
/// </summary>
[LydiusRule(
    "csharp/redundant-collection-copy",
    FindingKind.Sast,
    "Needless copy before iterating",
    Severity.Low,
    "ToCharArray(), ToArray() and ToList() called on a string or an array only to iterate it with foreach.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3456",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantCollectionCopyRule : CSharpNodeRule<ForEachStatementSyntax>
{
    protected override RuleMatch? Check(ForEachStatementSyntax node, SemanticModel model, CancellationToken ct) =>
        Expressions.Unwrap(node.Expression) is InvocationExpressionSyntax { ArgumentList.Arguments.Count: 0 } call && Facts.Receiver(call) is { } receiver
            && Facts.CalledName(call) is { } name && Facts.TypeOf(receiver, model, ct) is { } type
            && (name == "ToCharArray" && type.SpecialType == SpecialType.System_String || name is "ToArray" && type.TypeKind == TypeKind.Array)
            ? At(call, $"{name}() copies everything only to iterate over it. Iterate over {receiver} itself.")
            : null;
}
