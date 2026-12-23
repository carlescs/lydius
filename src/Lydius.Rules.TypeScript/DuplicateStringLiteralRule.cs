using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// String literals of ten characters or more written more often than the maximum in a file.
/// </summary>
[LydiusRule(
    "typescript/duplicate-string-literal",
    FindingKind.Sast,
    "Text repeated many times",
    Severity.Low,
    "String literals of ten characters or more written more often than the maximum in a file.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1192",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum repetitions", "The highest number of times the same text may be written in a file without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 1000)]
public sealed class DuplicateStringLiteralRule(RuleParameters? parameters = null) : TypeScriptNodeRule("program")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 3;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override TsRuleMatch? Check(TsNode node) =>
        node.Tree.Nodes("string").Where(s => s.Text.Length >= 12 && s.Parent?.Kind is not ("import_statement" or "export_statement" or "literal_type" or "jsx_attribute" or "expression_statement")).GroupBy(s => s.Text, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > maximum) is { } repeated
            ? At(repeated.First(), $"This text appears {repeated.Count()} times. Give it a name.")
            : null;
}
