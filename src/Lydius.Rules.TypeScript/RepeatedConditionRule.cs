using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>else if</c> branches and <c>case</c> labels whose condition an earlier one already covers: they never run.
/// </summary>
[LydiusRule(
    "typescript/repeated-condition",
    FindingKind.Sast,
    "Condition checked twice",
    Severity.Medium,
    "else if branches and case labels whose condition an earlier one already covers: they never run.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1862",
    Group = "Reliability")]
public sealed class RepeatedConditionRule() : TypeScriptNodeRule("if_statement", "switch_case")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Kind == "switch_case")
        {
            return node.Field("value") is { } value && Ts.IsPure(value) && node.Parent is { } body && body.NamedChildren.TakeWhile(c => !c.Equals(node)).Any(c => c.Kind == "switch_case" && Ts.Same(c.Field("value"), value))
                ? At(value, "An earlier case has the same value, so this one never runs.")
                : null;
        }

        var condition = node.Field("condition");
        for (var current = node; condition is not null && current.Parent is { Kind: "else_clause", Parent: { Kind: "if_statement" } before }; current = before)
        {
            if (Ts.Same(before.Field("condition"), condition) && Ts.IsPure(condition))
            {
                return At(condition, "An earlier branch checks the same, so this one never runs.");
            }
        }

        return null;
    }
}
