using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Expressions with more <c>&amp;&amp;</c>, <c>||</c> and <c>? :</c> than the maximum.
/// </summary>
[LydiusRule(
    "typescript/complex-condition",
    FindingKind.Sast,
    "Condition with many operators",
    Severity.Low,
    "Expressions with more &&, || and ? : than the maximum.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1067",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum operators", "The highest number of logical operators an expression may have without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 100)]
public sealed class ComplexConditionRule(RuleParameters? parameters = null) : TypeScriptNodeRule("binary_expression", "ternary_expression")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 3;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent is { } parent && !IsLogical(parent) && parent.Kind != "parenthesized_expression" && IsLogical(node) && Ts.Own(node).Append(node).Count(IsLogical) is var count && count > maximum && !node.Descendants().Any(d => d.Kind is "jsx_element" or "jsx_self_closing_element")
            ? At(node, $"This has {count} logical operators, above the maximum of {maximum}. Name its parts with variables or functions.")
            : null;

    private static bool IsLogical(TsNode node) => node.Kind == "ternary_expression" || node.Kind == "binary_expression" && Ts.Op(node) is "&&" or "||" or "??";
}
