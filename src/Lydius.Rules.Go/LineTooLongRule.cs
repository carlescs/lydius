using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Lines with more characters than the maximum.
/// </summary>
[LydiusRule(
    "go/line-too-long",
    FindingKind.Sast,
    "Line too long",
    Severity.Info,
    "Lines with more characters than the maximum.",
    HelpUri = "https://go.dev/wiki/CodeReviewComments#line-length",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum characters", "The highest number of characters a line may have without being reported.", Default = DefaultMaximum, Minimum = 40, Maximum = 1000)]
public sealed class LineTooLongRule(RuleParameters? parameters = null) : IGoRule
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 120;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    public IEnumerable<GoRuleMatch> Analyze(GoSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        var number = 0;
        foreach (var line in tree.Text.Split('\n'))
        {
            number++;
            ct.ThrowIfCancellationRequested();
            if (line.TrimEnd().Length > maximum && NodeAt(tree, number) is { } node)
            {
                yield return new GoRuleMatch(node, $"This line has {line.TrimEnd().Length} characters, above the maximum of {maximum}. Break it.");
            }
        }
    }

    /// <summary>The outermost thing that starts on the line; a line inside a raw string has none.</summary>
    private static GoNode? NodeAt(GoSyntaxTree tree, int line)
    {
        var node = tree.Root;
        while (node.StartLine < line || node.Equals(tree.Root))
        {
            if (node.NamedChildren.FirstOrDefault(c => c.EndLine >= line && c.StartLine <= line) is not { } inner)
            {
                return null;
            }

            node = inner;
        }

        return node;
    }
}
