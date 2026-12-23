using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Test methods with more assertions than the maximum.
/// </summary>
[LydiusRule(
    "java/too-many-assertions",
    FindingKind.Sast,
    "Test with too many assertions",
    Severity.Low,
    "Test methods with more assertions than the maximum.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5961",
    Group = "Tests",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum assertions", "The highest number of assertions a test may have without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 500)]
public sealed class TooManyAssertionsRule(RuleParameters? parameters = null) : JavaNodeRule("method_declaration")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 25;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsTest(node) && node.Descendants("method_invocation").Count(c => J.Name(c).StartsWith("assert", StringComparison.Ordinal) || J.Name(c) == "verify") is var count && count > maximum ? At(node.Field("name")!, $"This test has {count} assertions, above the maximum of {maximum}. Split it, so a failure says more.") : null;
}
