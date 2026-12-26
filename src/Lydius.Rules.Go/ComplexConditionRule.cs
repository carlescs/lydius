using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Expressions with more &amp;&amp; and || than the maximum.
/// </summary>
[LydiusRule(
    "go/complex-condition",
    FindingKind.Sast,
    "Condition with many operators",
    Severity.Low,
    "Expressions with more && and || than the maximum.",
    HelpUri = "https://go.dev/wiki/CodeReviewComments",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum operators", "The highest number of logical operators an expression may have without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 100)]
public sealed class ComplexConditionRule(RuleParameters? parameters = null) : GoNodeRule("binary_expression")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 3;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override GoRuleMatch? Check(GoNode node) =>
        IsLogical(node) && !node.Ancestors().TakeWhile(a => a.Kind is "binary_expression" or "parenthesized_expression" or "unary_expression").Any(IsLogical) && G.Own(node).Count(IsLogical) + 1 is var count && count > maximum
            ? At(node, $"This has {count} logical operators, above the maximum of {maximum}. Give parts of it a name.") : null;

    private static bool IsLogical(GoNode node) => node.Kind == "binary_expression" && G.Op(node) is "&&" or "||";
}
