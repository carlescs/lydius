using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Functions with more lines than the maximum.
/// </summary>
[LydiusRule(
    "go/function-too-long",
    FindingKind.Sast,
    "Function too long",
    Severity.Low,
    "Functions with more lines than the maximum.",
    HelpUri = "https://go.dev/wiki/CodeReviewComments",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum lines", "The highest number of lines a function may have without being reported.", Default = DefaultMaximum, Minimum = 5, Maximum = 10000)]
public sealed class FunctionTooLongRule(RuleParameters? parameters = null) : GoNodeRule("function_declaration", "method_declaration")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 100;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node) =>
        node.EndLine - node.StartLine + 1 is var lines && lines > maximum ? At(node.Field("name")!, $"This function has {lines} lines, above the maximum of {maximum}. Split it.") : null;
}
