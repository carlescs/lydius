using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// The same string written more often than the maximum in a file.
/// </summary>
[LydiusRule(
    "go/duplicate-string-literal",
    FindingKind.Sast,
    "String written many times",
    Severity.Low,
    "The same string written more often than the maximum in a file.",
    HelpUri = "https://go.dev/doc/effective_go#constants",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum repetitions", "Strings written more often than this in a file are reported once.", Default = DefaultMaximum, Minimum = 1, Maximum = 100)]
public sealed class DuplicateStringLiteralRule(RuleParameters? parameters = null) : IGoRule
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 3;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    public bool IncludesTests => false;

    public IEnumerable<GoRuleMatch> Analyze(GoSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        return tree.Nodes("interpreted_string_literal", "raw_string_literal")
            .Where(l => l.Text.Length >= 7 && l.Parent?.Kind is not ("import_spec" or "field_declaration"))
            .GroupBy(l => l.Text, StringComparer.Ordinal)
            .Where(g => g.Count() > maximum)
            .Select(g => new GoRuleMatch(g.First(), $"This string is written {g.Count()} times in this file. Give it a name in a constant."));
    }
}
