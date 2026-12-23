using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Expressions with more <c>&amp;&amp;</c>, <c>||</c> and <c>?:</c> than the maximum.
/// </summary>
[LydiusRule(
    "java/complex-condition",
    FindingKind.Sast,
    "Condition with too many parts",
    Severity.Low,
    "Expressions with more &&, || and ?: than the maximum.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1067",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum operators", "The highest number of logical operators an expression may have without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 100)]
public sealed class ComplexConditionRule(RuleParameters? parameters = null) : JavaNodeRule("binary_expression")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 3;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override JavaRuleMatch? Check(JavaNode node) =>
        IsLogical(node) && !(J.Outer(node) is { } outer && (IsLogical(outer) || outer.Kind is "unary_expression" or "ternary_expression")) && node.Descendants("binary_expression").Count(IsLogical) + node.Descendants("ternary_expression").Count() + 1 is var count && count > maximum && J.Method(node)?.Field("name")?.Text is not "equals" ? At(node, $"This has {count} logical operators, above the maximum of {maximum}. Give parts of it a name.") : null;

    private static bool IsLogical(JavaNode node) => node.Kind == "binary_expression" && J.Op(node) is "&&" or "||";
}
