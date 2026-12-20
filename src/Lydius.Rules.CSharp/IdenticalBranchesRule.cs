using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Conditional code whose branches all do the same thing: an <c>if</c>/<c>else if</c>/<c>else</c> chain ending in
/// <c>else</c>, a <c>switch</c> statement with a <c>default</c>, or a <c>switch</c> expression with a discard arm, whose
/// branches are written alike, and <c>c ? x : x</c>. The condition does not matter, which usually means a branch was
/// copied and not changed (CWE-1041). Chains without a final <c>else</c> or <c>default</c> are left out, since doing
/// nothing is then another branch.
/// </summary>
[LydiusRule(
    "csharp/identical-branches",
    FindingKind.Sast,
    "Identical branches",
    Severity.Medium,
    "if/else chains, switch statements and expressions, and ?: expressions whose branches are all the same.",
    HelpUri = "https://cwe.mitre.org/data/definitions/1041.html",
    Group = "Reliability")]
public sealed class IdenticalBranchesRule : ICSharpRule
{
    private static string Format(string what) =>
        $"Every branch of this {what} does the same thing, so the condition makes no difference (CWE-1041). Change the branch that was meant to differ, or remove the condition.";

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();
            switch (node)
            {
                case IfStatementSyntax { Parent: not ElseClauseSyntax } statement when AllSame(IfBranches(statement)):
                    yield return new RuleMatch(statement.Condition, Format("if/else chain"));
                    break;

                case ConditionalExpressionSyntax conditional when Expressions.AreSame(conditional.WhenTrue, conditional.WhenFalse):
                    yield return new RuleMatch(conditional, Format("conditional expression"));
                    break;

                case SwitchStatementSyntax { Sections.Count: > 1 } statement
                    when statement.Sections.Any(s => s.Labels.Any(l => l is DefaultSwitchLabelSyntax))
                        && AllSame(statement.Sections.Select(s => (IReadOnlyList<SyntaxNode>)[.. s.Statements.Where(st => st is not BreakStatementSyntax)])):
                    yield return new RuleMatch(statement.Expression, Format("switch statement"));
                    break;

                case SwitchExpressionSyntax { Arms.Count: > 1 } expression
                    when expression.Arms[^1] is { Pattern: DiscardPatternSyntax, WhenClause: null }
                        && expression.Arms.Skip(1).All(a => Expressions.AreSame(a.Expression, expression.Arms[0].Expression)):
                    yield return new RuleMatch(expression.GoverningExpression, Format("switch expression"));
                    break;
            }
        }
    }

    /// <summary>The statements of each branch, or nothing when the chain does not end in a plain <c>else</c>.</summary>
    private static List<IReadOnlyList<SyntaxNode>> IfBranches(IfStatementSyntax first)
    {
        var branches = new List<IReadOnlyList<SyntaxNode>>();
        StatementSyntax? current = first;
        while (current is IfStatementSyntax statement)
        {
            branches.Add(Statements(statement.Statement));
            if (statement.Else is null)
            {
                return [];
            }

            current = statement.Else.Statement;
        }

        branches.Add(Statements(current!));
        return branches;
    }

    private static List<SyntaxNode> Statements(StatementSyntax statement) =>
        statement is BlockSyntax block ? [.. block.Statements] : [statement];

    private static bool AllSame(IEnumerable<IReadOnlyList<SyntaxNode>> branches)
    {
        var list = branches.ToList();
        if (list.Count < 2 || list[0].Count == 0)
        {
            return false;
        }

        return list.Skip(1).All(b => b.Count == list[0].Count && b.Zip(list[0]).All(p => SyntaxFactory.AreEquivalent(p.First, p.Second, topLevel: false)));
    }
}
