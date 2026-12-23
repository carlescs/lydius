using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Files with more lines than the maximum.
/// </summary>
[LydiusRule(
    "typescript/file-too-long",
    FindingKind.Sast,
    "File too long",
    Severity.Low,
    "Files with more lines than the maximum.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-104",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum lines", "The highest number of lines a file may have without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 100000)]
public sealed class FileTooLongRule(RuleParameters? parameters = null) : TypeScriptNodeRule("program")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 1000;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override TsRuleMatch? Check(TsNode node) =>
        node.EndLine > maximum ? At(node.NamedChildren.First(), $"This file has {node.EndLine} lines, above the maximum of {maximum}. Split it by subject.") : null;
}
