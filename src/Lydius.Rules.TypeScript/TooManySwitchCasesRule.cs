using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>switch</c> statements with more cases than the maximum.
/// </summary>
[LydiusRule(
    "typescript/too-many-switch-cases",
    FindingKind.Sast,
    "Too many cases",
    Severity.Low,
    "switch statements with more cases than the maximum.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1479",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum cases", "The highest number of cases a switch may have without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 1000)]
public sealed class TooManySwitchCasesRule(RuleParameters? parameters = null) : TypeScriptNodeRule("switch_statement")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 30;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("body")?.NamedChildren.Count(c => c.Kind == "switch_case" && Ts.Statements(c).Count > 0) is { } count && count > maximum ? At(node, $"This has {count} cases, above the maximum of {maximum}. Use an object or Map.") : null;
}
