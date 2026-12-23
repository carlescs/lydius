using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Cases with more lines than the maximum.
/// </summary>
[LydiusRule(
    "java/long-switch-case",
    FindingKind.Sast,
    "Long case",
    Severity.Low,
    "Cases with more lines than the maximum.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1151",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum lines", "The highest number of lines a case may have without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 1000)]
public sealed class LongSwitchCaseRule(RuleParameters? parameters = null) : JavaNodeRule("switch_block_statement_group", "switch_rule")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 10;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.EndLine - node.StartLine is var lines && lines > maximum ? At(node, $"This case has {lines} lines, above the maximum of {maximum}. Move it to a method.") : null;
}
