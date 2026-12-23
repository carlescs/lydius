using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>else if</c> branches and cases with the same code (of two lines or more) as another.
/// </summary>
[LydiusRule(
    "java/duplicate-branch",
    FindingKind.Sast,
    "Two branches that do the same",
    Severity.Low,
    "else if branches and cases with the same code (of two lines or more) as another.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1871",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class DuplicateBranchRule() : JavaNodeRule("if_statement", "switch_block_statement_group")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Kind == "if_statement")
        {
            var body = node.Field("consequence")!;
            if (J.Statements(body).Count < 2 && body.EndLine - body.StartLine < 3)
            {
                return null;
            }

            for (var branch = node; branch.Parent is { Kind: "if_statement" } before && branch.Equals(before.Field("alternative")); branch = before)
            {
                if (J.Same(before.Field("consequence"), body))
                {
                    return At(body, "An earlier branch does the same. Join the conditions with ||.");
                }
            }

            return null;
        }

        var own = Code(node);
        return own.Length > 0 && J.Statements(node).Count > 2 && node.Parent!.NamedChildren.TakeWhile(g => !g.Equals(node)).Any(g => g.Kind == node.Kind && Code(g) == own) ? At(node, "An earlier case does the same. Join them.") : null;
    }

    private static string Code(JavaNode group) => string.Join('\n', J.Statements(group).Select(s => s.Text.Trim()));
}
