using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Inner classes with more lines than the maximum.
/// </summary>
[LydiusRule(
    "java/long-inner-class",
    FindingKind.Sast,
    "Inner class too long",
    Severity.Info,
    "Inner classes with more lines than the maximum.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2972",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum lines", "The highest number of lines an inner class may have without being reported.", Default = DefaultMaximum, Minimum = 5, Maximum = 1000)]
public sealed class LongInnerClassRule(RuleParameters? parameters = null) : JavaNodeRule("class_declaration")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 25;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Ancestors().Any(a => a.Kind is "class_body" or "interface_body") && node.EndLine - node.StartLine + 1 is var lines && lines > maximum ? At(node.Field("name")!, $"This inner class has {lines} lines, above the maximum of {maximum}. Give it a file.") : null;
}
