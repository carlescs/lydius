using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Files with more lines than the maximum.
/// </summary>
[LydiusRule(
    "java/file-too-long",
    FindingKind.Sast,
    "File too long",
    Severity.Low,
    "Files with more lines than the maximum.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-104",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum lines", "The highest number of lines a file may have without being reported.", Default = DefaultMaximum, Minimum = 10, Maximum = 100000)]
public sealed class FileTooLongRule(RuleParameters? parameters = null) : JavaNodeRule("program")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 1000;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Tree.Text.AsSpan().Count('\n') + 1 is var lines && lines > maximum && node.NamedChildren.FirstOrDefault(c => !J.IsComment(c)) is { } first ? At(first, $"This file has {lines} lines, above the maximum of {maximum}. Split it.") : null;
}
