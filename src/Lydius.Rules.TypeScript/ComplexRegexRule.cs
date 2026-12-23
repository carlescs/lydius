using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Regexes with a higher complexity (alternatives, quantifiers, classes and lookarounds, more when nested) than the
/// maximum.
/// </summary>
[LydiusRule(
    "typescript/complex-regex",
    FindingKind.Sast,
    "Regular expression that is hard to read",
    Severity.Low,
    "Regexes with a higher complexity (alternatives, quantifiers, classes and lookarounds, more when nested) than the maximum.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-5843",
    Group = "Regular expressions",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum complexity", "The highest complexity a regular expression may have without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 1000)]
public sealed class ComplexRegexRule(RuleParameters? parameters = null) : TypeScriptNodeRule("regex", "new_expression", "call_expression")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 20;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override TsRuleMatch? Check(TsNode node) =>
        Regexes.Pattern(node) is { } pattern && RegexLint.Complexity(pattern) is var complexity && complexity > maximum ? At(node, $"This has a complexity of {complexity}, above the maximum of {maximum}. Split it, or do part of it in code.") : null;
}
