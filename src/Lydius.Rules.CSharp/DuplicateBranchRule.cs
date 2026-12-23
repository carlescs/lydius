using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Branches of an <c>if</c> chain or <c>switch</c> whose code is the same as another branch's, two statements or
/// longer: merge their conditions, or fix the copy.
/// </summary>
[LydiusRule(
    "csharp/duplicate-branch",
    FindingKind.Sast,
    "Two branches with the same code",
    Severity.Low,
    "Branches of an if chain or switch whose code is the same as another branch's, two statements or longer: merge their conditions, or fix the copy.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1871",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class DuplicateBranchRule : CSharpNodeRule<StatementSyntax>
{
    protected override RuleMatch? Check(StatementSyntax node, SemanticModel model, CancellationToken ct) =>
        node switch
        {
            BlockSyntax { Statements.Count: > 1, Parent: IfStatementSyntax or ElseClauseSyntax } block when Earlier(block).Any(b => SyntaxFactory.AreEquivalent(b, block, topLevel: false))
                => At(block, block.OpenBraceToken, "This branch does the same as an earlier one. Merge their conditions, or change the copy."),
            SwitchStatementSyntax { Sections: var sections } when sections.Where((s, i) => s.Statements.Count > 2 && sections.Take(i).Any(e => SyntaxFactory.AreEquivalent(e.Statements, s.Statements, topLevel: false) && !DeclaresPattern(s) && !DeclaresPattern(e))).FirstOrDefault() is { } copy
                => At(copy.Labels[0], "This case does the same as an earlier one. Give them one body, or change the copy."),
            _ => null,
        };

    private static bool DeclaresPattern(SwitchSectionSyntax section) => section.Labels.Any(l => l is CasePatternSwitchLabelSyntax);

    /// <summary>The branches before this one in the same chain.</summary>
    private static IEnumerable<StatementSyntax> Earlier(BlockSyntax block)
    {
        var current = block.Parent is ElseClauseSyntax final ? final.Parent as IfStatementSyntax : (block.Parent?.Parent as ElseClauseSyntax)?.Parent as IfStatementSyntax;
        for (; current is not null; current = (current.Parent as ElseClauseSyntax)?.Parent as IfStatementSyntax)
        {
            yield return current.Statement;
        }
    }
}
