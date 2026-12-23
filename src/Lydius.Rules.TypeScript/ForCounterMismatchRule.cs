using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>for</c> loops whose step changes none of the variables in the condition.
/// </summary>
[LydiusRule(
    "typescript/for-counter-mismatch",
    FindingKind.Sast,
    "for step on another variable",
    Severity.Medium,
    "for loops whose step changes none of the variables in the condition.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1994",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class ForCounterMismatchRule() : TypeScriptNodeRule("for_statement")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        var condition = node.Field("condition");
        if (condition is null || node.Field("increment") is not { } step || condition.Kind == "empty_statement" || condition.Descendants("call_expression").Any() || condition.Kind == "call_expression")
        {
            return null;
        }

        var changed = step.Descendants().Append(step).Where(n => n.Kind is "assignment_expression" or "augmented_assignment_expression" or "update_expression").Select(n => (n.Field("left") ?? n.Field("argument"))?.Text).OfType<string>().ToList();
        var read = condition.Descendants().Append(condition).Where(n => n.Kind is "identifier" or "member_expression").Select(n => n.Text).ToHashSet(StringComparer.Ordinal);
        return changed.Count > 0 && read.Count > 0 && !changed.Exists(read.Contains) ? At(step, "The condition never looks at what this changes. Use the same variable in both.") : null;
    }
}
