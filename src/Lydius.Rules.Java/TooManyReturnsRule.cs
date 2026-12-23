using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Methods with more <c>return</c> statements than the maximum.
/// </summary>
[LydiusRule(
    "java/too-many-returns",
    FindingKind.Sast,
    "Method with too many returns",
    Severity.Low,
    "Methods with more return statements than the maximum.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1142",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum returns", "The highest number of return statements a method may have without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 100)]
public sealed class TooManyReturnsRule(RuleParameters? parameters = null) : JavaNodeRule("method_declaration")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 3;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Own(node).Count(n => n.Kind == "return_statement") is var count && count > maximum && node.Field("name")?.Text != "equals" ? At(node.Field("name")!, $"This has {count} returns, above the maximum of {maximum}.") : null;
}
