using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>if … else</c>, <c>? :</c> and <c>switch</c> with a default whose branches are all the same.
/// </summary>
[LydiusRule(
    "typescript/same-branches",
    FindingKind.Sast,
    "Every branch does the same",
    Severity.Medium,
    "if … else, ? : and switch with a default whose branches are all the same.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-3923",
    Group = "Reliability")]
public sealed class SameBranchesRule() : TypeScriptNodeRule("if_statement", "ternary_expression", "switch_statement")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Kind == "switch_statement")
        {
            return CheckSwitch(node);
        }

        var branches = node.Kind == "ternary_expression" ? [node.Field("consequence"), node.Field("alternative")] : Branches(node);
        return branches.Count > 1 && branches.TrueForAll(b => b is not null && b.Text == branches[0]!.Text) && branches[0] is { } first && (first.Kind != "statement_block" || Ts.Statements(first).Count > 0)
            ? At(node, "Every branch does the same. Remove the condition, or fix the copy.")
            : null;
    }

    private static string Text(List<TsNode> statements) => string.Join('\n', statements.Where(s => s.Kind != "break_statement").Select(s => s.Text));

    private static TsRuleMatch? CheckSwitch(TsNode node)
    {
        var cases = (node.Field("body")?.NamedChildren ?? []).Where(c => c.Kind is "switch_case" or "switch_default").ToList();
        var bodies = cases.ConvertAll(Ts.Statements);
        return bodies.Count > 1 && cases.Exists(c => c.Kind == "switch_default") && bodies.TrueForAll(b => b.Count > 0 && Text(b) == Text(bodies[0])) ? At(node, "Every case does the same. Remove the switch, or fix the copy.") : null;
    }

    /// <summary>The branches of an if statement and those after it; the last is null without an else.</summary>
    private static List<TsNode?> Branches(TsNode node)
    {
        var branches = new List<TsNode?>();
        if (node.Parent?.Kind == "else_clause")
        {
            return branches;
        }

        TsNode? rest = node;
        while (rest?.Kind == "if_statement")
        {
            branches.Add(rest.Field("consequence"));
            rest = rest.Field("alternative")?.NamedChildren.FirstOrDefault(c => c.Kind != "comment");
        }

        branches.Add(rest);
        return branches;
    }
}
