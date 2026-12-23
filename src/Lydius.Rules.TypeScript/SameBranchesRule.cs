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
        var branches = new List<TsNode?>();
        switch (node.Kind)
        {
            case "ternary_expression":
                branches.AddRange([node.Field("consequence"), node.Field("alternative")]);
                break;
            case "if_statement" when node.Parent?.Kind != "else_clause":
                for (var current = node; current is not null;)
                {
                    branches.Add(current.Field("consequence"));
                    var rest = current.Field("alternative")?.NamedChildren.FirstOrDefault(c => c.Kind != "comment");
                    current = rest?.Kind == "if_statement" ? rest : null;
                    if (current is null)
                    {
                        branches.Add(rest);
                    }
                }

                break;
            case "switch_statement" when node.Field("body")?.NamedChildren.Any(c => c.Kind == "switch_default") == true:
                var bodies = node.Field("body")!.NamedChildren.Where(c => c.Kind is "switch_case" or "switch_default").Select(Ts.Statements).ToList();
                return bodies.Count > 1 && bodies.TrueForAll(b => b.Count > 0 && Text(b) == Text(bodies[0])) ? At(node, "Every case does the same. Remove the switch, or fix the copy.") : null;
        }

        return branches.Count > 1 && branches.TrueForAll(b => b is not null && b.Text == branches[0]!.Text) && branches[0] is { } first && (first.Kind != "statement_block" || Ts.Statements(first).Count > 0)
            ? At(node, "Every branch does the same. Remove the condition, or fix the copy.")
            : null;
    }

    private static string Text(List<TsNode> statements) => string.Join('\n', statements.Where(s => s.Kind != "break_statement").Select(s => s.Text));
}
