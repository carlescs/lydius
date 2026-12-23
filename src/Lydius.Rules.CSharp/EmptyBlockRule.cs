using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Blocks of <c>if</c>, <c>else</c>, loops, <c>using</c>, <c>lock</c> and <c>finally</c> with nothing in them, not
/// even a comment.
/// </summary>
[LydiusRule(
    "csharp/empty-block",
    FindingKind.Sast,
    "Empty block",
    Severity.Low,
    "Blocks of if, else, loops, using, lock and finally with nothing in them, not even a comment.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-108",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class EmptyBlockRule : CSharpNodeRule<BlockSyntax>
{
    protected override RuleMatch? Check(BlockSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Statements.Count == 0 && node.Parent is IfStatementSyntax or ElseClauseSyntax or ForStatementSyntax or ForEachStatementSyntax or DoStatementSyntax or UsingStatementSyntax or LockStatementSyntax or FinallyClauseSyntax or TryStatementSyntax && !node.DescendantTrivia().Any(t => t.IsKind(SyntaxKind.SingleLineCommentTrivia) || t.IsKind(SyntaxKind.MultiLineCommentTrivia) || t.IsKind(SyntaxKind.DisabledTextTrivia)) ? At(node, "Nothing happens here. Finish it, remove it, or say in a comment why it is empty.") : null;
}
