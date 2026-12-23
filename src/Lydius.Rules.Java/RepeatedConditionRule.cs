using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>else if</c> with a condition that an earlier branch has.
/// </summary>
[LydiusRule(
    "java/repeated-condition",
    FindingKind.Sast,
    "Condition already tested in the chain",
    Severity.Medium,
    "else if with a condition that an earlier branch has.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1862",
    Group = "Reliability")]
public sealed class RepeatedConditionRule() : JavaNodeRule("if_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Field("condition") is not { } condition || !J.IsPure(condition))
        {
            return null;
        }

        for (var branch = node; branch.Parent is { Kind: "if_statement" } before && branch.Equals(before.Field("alternative")); branch = before)
        {
            if (J.Same(before.Field("condition"), condition))
            {
                return At(condition, "An earlier branch has the same condition, so this one never runs.");
            }
        }

        return null;
    }
}
