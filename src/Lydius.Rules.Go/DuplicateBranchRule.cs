using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Branches of an if or switch that repeat an earlier branch of at least two lines.
/// </summary>
[LydiusRule(
    "go/duplicate-branch",
    FindingKind.Sast,
    "Two branches that do the same",
    Severity.Low,
    "Branches of an if or switch that repeat an earlier branch of at least two lines.",
    HelpUri = "https://cwe.mitre.org/data/definitions/1041.html",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class DuplicateBranchRule() : GoNodeRule("if_statement", "expression_case")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        if (node.Kind == "if_statement")
        {
            var body = node.Field("consequence")!;
            if (G.Statements(body).Count < 2 || node.Field("initializer") is not null)
            {
                return null;
            }

            for (var branch = node; G.IsElseIf(branch); branch = branch.Parent!)
            {
                if (branch.Parent!.Field("initializer") is null && G.Same(branch.Parent.Field("consequence"), body))
                {
                    return At(body, "An earlier branch does the same. Join the conditions with ||.");
                }
            }

            return null;
        }

        var own = Code(node);
        return G.Statements(node).Count > 1 && node.Parent!.NamedChildren.TakeWhile(c => !c.Equals(node)).Any(c => c.Kind == "expression_case" && Code(c) == own) ? new GoRuleMatch(node.Field("value")!, "An earlier case does the same. Join them: case a, b.", SnippetNode: node) : null;
    }

    private static string? Code(GoNode branch) => branch.NamedChildren.FirstOrDefault(c => c.Kind == "statement_list")?.Text.Trim();
}
