using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>for</c> loops with only a condition.
/// </summary>
[LydiusRule(
    "csharp/for-as-while",
    FindingKind.Sast,
    "for loop that is a while loop",
    Severity.Low,
    "for loops with only a condition.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1264",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ForAsWhileRule : CSharpNodeRule<ForStatementSyntax>
{
    protected override RuleMatch? Check(ForStatementSyntax node, SemanticModel model, CancellationToken ct) =>
        node is { Declaration: null, Initializers.Count: 0, Incrementors.Count: 0, Condition: not null } ? At(node, node.ForKeyword, "This loop only has a condition. Write it as a while loop.") : null;
}
