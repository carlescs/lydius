using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// if … else and switch statements whose branches are all the same.
/// </summary>
[LydiusRule(
    "go/same-branches",
    FindingKind.Sast,
    "All branches do the same",
    Severity.Medium,
    "if … else and switch statements whose branches are all the same.",
    HelpUri = "https://cwe.mitre.org/data/definitions/1041.html",
    Group = "Reliability")]
public sealed class SameBranchesRule() : GoNodeRule("if_statement", "expression_switch_statement")
{
    protected override GoRuleMatch? Check(GoNode node)
    {
        if (node.Kind == "if_statement" && G.IsElseIf(node))
        {
            return null;
        }

        var branches = node.Kind == "if_statement" ? Branches(node) : node.NamedChildren.Where(G.IsCase).ToList();
        var isComplete = node.Kind == "if_statement" ? branches.Count > 1 && branches[^1].Kind == "block" && EndsWithElse(node) : branches.Count > 1 && branches.Exists(b => b.Kind == "default_case");
        return isComplete && Code(branches[0]).Length > 0 && branches.TrueForAll(b => Code(b) == Code(branches[0])) ? new GoRuleMatch(node.Field("condition") ?? node.Field("value") ?? node, "Every branch does the same. Remove the condition, or correct a branch.", SnippetNode: node) : null;
    }

    private static List<GoNode> Branches(GoNode statement)
    {
        var branches = new List<GoNode>();
        for (var branch = statement; branch is not null; branch = branch.Field("alternative"))
        {
            branches.Add(branch.Field("consequence") ?? branch);
        }

        return branches;
    }

    private static bool EndsWithElse(GoNode statement)
    {
        var last = statement;
        while (last.Field("alternative") is { } next)
        {
            last = next;
        }

        return last.Kind == "block";
    }

    private static string Code(GoNode branch) => string.Join('\n', G.Statements(branch).Select(G.Tokens));
}
