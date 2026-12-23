using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Four or more <c>else if</c> that compare the same variable with constants.
/// </summary>
[LydiusRule(
    "java/switch-instead-of-if-chain",
    FindingKind.Sast,
    "Chain of comparisons with one variable",
    Severity.Info,
    "Four or more else if that compare the same variable with constants.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2196",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class SwitchInsteadOfIfChainRule() : JavaNodeRule("if_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Parent is { Kind: "if_statement" } parent && node.Equals(parent.Field("alternative")))
        {
            return null;
        }

        var count = 0;
        var name = Compared(node);
        for (var branch = node; branch is { Kind: "if_statement" } && name is not null && Compared(branch) == name; branch = branch.Field("alternative"))
        {
            count++;
        }

        return count > 3 ? At(node, $"Each branch compares {name}. A switch shows the values at a glance.") : null;
    }

    private static string? Compared(JavaNode statement)
    {
        if (J.Inner(statement.Field("condition")!) is { } condition)
        {
            if (condition.Kind == "binary_expression" && J.Op(condition) == "==" && J.IsNumber(condition.Field("right")))
            {
                return condition.Field("left")?.Text;
            }

            if (J.Name(condition) == "equals")
            {
                if (J.Receiver(condition)?.Kind == "string_literal")
                {
                    return J.Arg(condition, 0)?.Text;
                }

                return J.Arg(condition, 0)?.Kind == "string_literal" ? J.Receiver(condition)?.Text : null;
            }

            return null;
        }

        return null;
    }
}
