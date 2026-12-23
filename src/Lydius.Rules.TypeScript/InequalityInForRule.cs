using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>i !== n</c> with a step other than one: the loop runs past <c>n</c> when it is never hit exactly.
/// </summary>
[LydiusRule(
    "typescript/inequality-in-for",
    FindingKind.Sast,
    "!= in the condition of a for",
    Severity.Low,
    "i !== n with a step other than one: the loop runs past n when it is never hit exactly.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-888",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class InequalityInForRule() : TypeScriptNodeRule("for_statement")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Field("condition") is { } condition && Ts.Inner(condition.Kind == "expression_statement" ? condition.NamedChildren.First() : condition) is { Kind: "binary_expression" } check && Ts.Op(check) is "!=" or "!==" && check.Field("right") is { } limit && !Ts.IsNullish(limit)
            && node.Field("increment") is { Kind: "augmented_assignment_expression" } step && step.Field("left")?.Text == check.Field("left")?.Text && step.Field("right") is { Kind: "number", Text: not "1" })
        {
            return At(check, "If the counter steps over the limit, this never ends. Use < or >.");
        }

        return null;
    }
}
