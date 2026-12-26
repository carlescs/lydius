using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Files with more lines than the maximum.
/// </summary>
[LydiusRule(
    "go/file-too-long",
    FindingKind.Sast,
    "File too long",
    Severity.Low,
    "Files with more lines than the maximum.",
    HelpUri = "https://go.dev/wiki/CodeReviewComments",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum lines", "The highest number of lines a file may have without being reported.", Default = DefaultMaximum, Minimum = 10, Maximum = 100000)]
public sealed class FileTooLongRule(RuleParameters? parameters = null) : GoNodeRule("source_file")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 1000;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node) =>
        node.Tree.Text.AsSpan().Count('\n') + 1 is var lines && lines > maximum && node.NamedChildren.FirstOrDefault(c => c.Kind == "package_clause") is { } first ? At(first, $"This file has {lines} lines, above the maximum of {maximum}. Split it.") : null;
}
