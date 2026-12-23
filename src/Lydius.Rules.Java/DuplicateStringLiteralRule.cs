using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// String literals of 5 characters or more written more often than the maximum in one file, annotations left out.
/// </summary>
[LydiusRule(
    "java/duplicate-string-literal",
    FindingKind.Sast,
    "String repeated in a file",
    Severity.Low,
    "String literals of 5 characters or more written more often than the maximum in one file, annotations left out.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1192",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum repetitions", "Strings written more often than this in a file are reported once.", Default = DefaultMaximum, Minimum = 1, Maximum = 100)]
public sealed class DuplicateStringLiteralRule(RuleParameters? parameters = null) : IJavaRule
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 3;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    public IEnumerable<JavaRuleMatch> Analyze(JavaSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        return tree.Nodes("string_literal")
            .Where(l => l.Text.Length >= 7 && !l.Ancestors().Any(a => a.Kind == "annotation"))
            .GroupBy(l => l.Text, StringComparer.Ordinal)
            .Where(g => g.Count() > maximum)
            .Select(g => new JavaRuleMatch(g.First(), $"This string is written {g.Count()} times in this file. Give it a name in a constant."));
    }
}
