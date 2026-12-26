using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Functions with more parameters than the maximum.
/// </summary>
[LydiusRule(
    "go/too-many-parameters",
    FindingKind.Sast,
    "Too many parameters",
    Severity.Low,
    "Functions with more parameters than the maximum.",
    HelpUri = "https://go.dev/wiki/CodeReviewComments",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum parameters", "The highest number of parameters a function may have without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 50)]
public sealed class TooManyParametersRule(RuleParameters? parameters = null) : GoNodeRule("function_declaration", "method_declaration", "func_literal")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 7;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override GoRuleMatch? Check(GoNode node) =>
        G.Parameters(node).Count() is var count && count > maximum ? At(node.Field("name") ?? node.Field("parameters")!, $"This has {count} parameters, above the maximum of {maximum}. Group them in a struct.") : null;
}
