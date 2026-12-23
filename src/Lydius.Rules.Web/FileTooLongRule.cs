using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Files with more lines than the maximum.
/// </summary>
[LydiusRule(
    "html/file-too-long",
    FindingKind.Sast,
    "File too long",
    Severity.Low,
    "Files with more lines than the maximum.",
    HelpUri = "https://angular.dev/style-guide",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum lines", "The highest number of lines a file may have without being reported.", Default = DefaultMaximum, Minimum = 10, Maximum = 100000)]
public sealed class FileTooLongRule(RuleParameters? parameters = null) : IHtmlRule
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 1000;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        var lines = tree.Text.AsSpan().Count('\n') + 1;
        return lines > maximum && tree.Elements().FirstOrDefault() is { } first ? [new WebRuleMatch(first.Tag, $"This file has {lines} lines, above the maximum of {maximum}. Split it.")] : [];
    }
}
