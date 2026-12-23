using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>if</c>/<c>else</c> chains, <c>switch</c> statements and conditional expressions whose branches are all equal.
/// </summary>
[LydiusRule(
    "java/same-branches",
    FindingKind.Sast,
    "All branches do the same",
    Severity.Medium,
    "if/else chains, switch statements and conditional expressions whose branches are all equal.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3923",
    Group = "Reliability")]
public sealed class SameBranchesRule() : JavaNodeRule("if_statement", "ternary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Kind == "ternary_expression")
        {
            return J.Same(node.Field("consequence"), node.Field("alternative")) ? At(node, "Both results are the same, so the condition does nothing.") : null;
        }

        if (node.Parent?.Kind == "if_statement" && node.Equals(node.Parent.Field("alternative")))
        {
            return null;
        }

        var first = node.Field("consequence");
        var current = node;
        while (current.Field("alternative") is { } other)
        {
            if (other.Kind != "if_statement")
            {
                return J.Same(first, other) && J.Statements(first).Count > 0 ? At(node, "All branches do the same, so the condition does nothing.") : null;
            }

            if (!J.Same(first, other.Field("consequence")))
            {
                return null;
            }

            current = other;
        }

        return null;
    }
}
