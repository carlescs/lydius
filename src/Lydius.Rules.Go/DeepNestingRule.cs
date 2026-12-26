using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// if, for, switch and select nested deeper than the maximum.
/// </summary>
[LydiusRule(
    "go/deep-nesting",
    FindingKind.Sast,
    "Deep nesting",
    Severity.Low,
    "if, for, switch and select nested deeper than the maximum.",
    HelpUri = "https://go.dev/wiki/CodeReviewComments#indent-error-flow",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum depth", "The deepest nesting that is not reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 50)]
public sealed class DeepNestingRule(RuleParameters? parameters = null) : GoNodeRule("if_statement", "for_statement", "expression_switch_statement", "type_switch_statement", "select_statement")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 4;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override GoRuleMatch? Check(GoNode node) =>
        !G.IsElseIf(node) && node.Ancestors().TakeWhile(a => !G.IsFunction(a)).Count(a => (a.Kind is "if_statement" or "for_statement" || G.IsSwitch(a)) && !G.IsElseIf(a)) == maximum
            ? At(node, $"This is nested deeper than {maximum} levels. Return early, or move it to a function.") : null;
}
