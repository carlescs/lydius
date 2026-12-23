using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>switch</c> with more cases than the maximum.
/// </summary>
[LydiusRule(
    "java/too-many-switch-cases",
    FindingKind.Sast,
    "Switch with too many cases",
    Severity.Low,
    "switch with more cases than the maximum.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1479",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum cases", "The highest number of cases a switch may have without being reported.", Default = DefaultMaximum, Minimum = 2, Maximum = 1000)]
public sealed class TooManySwitchCasesRule(RuleParameters? parameters = null) : JavaNodeRule("switch_expression")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 30;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("body")?.NamedChildren.Count() is { } count && count > maximum ? At(node, $"This has {count} cases, above the maximum of {maximum}. Use a map, or a method on the enum.") : null;
}
