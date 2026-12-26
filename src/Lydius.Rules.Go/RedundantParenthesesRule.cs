using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Double parentheses, and parentheses around a whole condition, value or result.
/// </summary>
[LydiusRule(
    "go/redundant-parentheses",
    FindingKind.Sast,
    "Parentheses that do nothing",
    Severity.Info,
    "Double parentheses, and parentheses around a whole condition, value or result.",
    HelpUri = "https://go.dev/doc/effective_go#control-structures",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantParenthesesRule() : GoNodeRule("parenthesized_expression")
{
    protected override GoRuleMatch? Check(GoNode node)
    {
        if (node.NamedChildren.FirstOrDefault(c => c.Kind != "comment") is not { } inner || node.StartLine != node.EndLine)
        {
            return null;
        }

        if (inner.Kind == "parenthesized_expression")
        {
            return At(node, "One pair is enough.");
        }

        // Parentheses around a composite literal in a condition are needed.
        var isWhole = node.Parent is { Kind: "if_statement" or "for_statement" or "expression_switch_statement" } statement && !inner.Descendants("composite_literal").Append(inner).Any(c => c.Kind == "composite_literal") && !node.Equals(statement.Field("body"))
            || node.Parent is { Kind: "expression_list", Parent.Kind: "return_statement" };
        return isWhole ? At(node, "The parentheses do nothing here. Remove them.") : null;
    }
}
