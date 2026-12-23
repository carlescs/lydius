using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Methods with more lines than the maximum.
/// </summary>
[LydiusRule(
    "java/method-too-long",
    FindingKind.Sast,
    "Method too long",
    Severity.Low,
    "Methods with more lines than the maximum.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-138",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum lines", "The highest number of lines a method may have without being reported.", Default = DefaultMaximum, Minimum = 5, Maximum = 10000)]
public sealed class MethodTooLongRule(RuleParameters? parameters = null) : JavaNodeRule("method_declaration", "constructor_declaration")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 100;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.EndLine - node.StartLine + 1 is var lines && lines > maximum ? At(node.Field("name")!, $"This method has {lines} lines, above the maximum of {maximum}. Split it.") : null;
}
