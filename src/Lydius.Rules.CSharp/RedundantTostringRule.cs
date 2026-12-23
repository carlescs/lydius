using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>ToString()</c> on a string, and on a part of a string concatenation.
/// </summary>
[LydiusRule(
    "csharp/redundant-tostring",
    FindingKind.Sast,
    "Redundant ToString",
    Severity.Info,
    "ToString() on a string, and on a part of a string concatenation.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1858",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantTostringRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.ArgumentList.Arguments.Count == 0 && Facts.CalledName(node) == "ToString" && Facts.Receiver(node) is { } receiver and not BaseExpressionSyntax
            && Facts.TypeOf(receiver, model, ct)?.SpecialType == SpecialType.System_String
            ? At(node, "This is a string already. Remove ToString().")
            : null;
}
