using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// switch statements with more cases than the maximum.
/// </summary>
[LydiusRule(
    "go/too-many-switch-cases",
    FindingKind.Sast,
    "switch with many cases",
    Severity.Low,
    "switch statements with more cases than the maximum.",
    HelpUri = "https://go.dev/doc/effective_go#maps",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum cases", "The highest number of cases a switch may have without being reported.", Default = DefaultMaximum, Minimum = 2, Maximum = 1000)]
public sealed class TooManySwitchCasesRule(RuleParameters? parameters = null) : GoNodeRule("expression_switch_statement", "type_switch_statement")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 30;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override GoRuleMatch? Check(GoNode node) =>
        node.NamedChildren.Count(c => c.Kind is "expression_case" or "type_case") is var count && count > maximum ? new GoRuleMatch(node.Field("value") ?? node, $"This switch has {count} cases, above the maximum of {maximum}. A map may show them better.", SnippetNode: node) : null;
}
