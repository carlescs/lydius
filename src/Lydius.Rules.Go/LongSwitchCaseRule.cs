using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Cases with more lines than the maximum.
/// </summary>
[LydiusRule(
    "go/long-switch-case",
    FindingKind.Sast,
    "Case with many lines",
    Severity.Low,
    "Cases with more lines than the maximum.",
    HelpUri = "https://go.dev/doc/effective_go#switch",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum lines", "The highest number of lines a case may have without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 1000)]
public sealed class LongSwitchCaseRule(RuleParameters? parameters = null) : GoNodeRule("expression_case", "type_case", "communication_case", "default_case")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 15;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node) =>
        G.Statements(node) is [{ } first, ..] statements && statements[^1].EndLine - first.StartLine + 1 is var lines && lines > maximum ? new GoRuleMatch(node.NamedChildren.First(), $"This case has {lines} lines, above the maximum of {maximum}. Move it to a function.", SnippetNode: node) : null;
}
