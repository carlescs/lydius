using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>try</c> statements right after each other whose <c>catch</c> and <c>finally</c> parts are the same.
/// </summary>
[LydiusRule(
    "csharp/mergeable-try",
    FindingKind.Sast,
    "Two try statements with the same handlers",
    Severity.Info,
    "try statements right after each other whose catch and finally parts are the same.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2327",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class MergeableTryRule : CSharpNodeRule<TryStatementSyntax>
{
    protected override RuleMatch? Check(TryStatementSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Parent is BlockSyntax block && block.Statements.IndexOf(node) is var index && index > 0 && block.Statements[index - 1] is TryStatementSyntax before && before.Catches.Count == node.Catches.Count && before.Catches.Zip(node.Catches).All(p => SyntaxFactory.AreEquivalent(p.First, p.Second)) && SyntaxFactory.AreEquivalent(before.Finally, node.Finally) && node.Catches.All(c => c.Block.DescendantNodes().Any(d => d is ReturnStatementSyntax or ThrowStatementSyntax)) ? At(node, "It handles errors like the one before. Put both in one try.") : null;
}
