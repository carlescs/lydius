using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Classes that name more types than the maximum.
/// </summary>
[LydiusRule(
    "java/high-coupling",
    FindingKind.Sast,
    "Class that uses too many types",
    Severity.Low,
    "Classes that name more types than the maximum.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1200",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum types", "The highest number of other types a class may name without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 1000)]
public sealed class HighCouplingRule(RuleParameters? parameters = null) : JavaNodeRule("class_declaration")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 30;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Descendants("type_identifier").Select(t => t.Text).Distinct(StringComparer.Ordinal).Count(t => t != node.Field("name")!.Text && t.Length > 1) is var count && count > maximum ? At(node.Field("name")!, $"This class names {count} types, above the maximum of {maximum}. Split it.") : null;
}
