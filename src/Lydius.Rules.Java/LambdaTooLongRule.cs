using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Lambdas and anonymous classes with more lines than the maximum.
/// </summary>
[LydiusRule(
    "java/lambda-too-long",
    FindingKind.Sast,
    "Lambda too long",
    Severity.Low,
    "Lambdas and anonymous classes with more lines than the maximum.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5612",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum lines", "The highest number of lines a lambda or anonymous class may have without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 10000)]
public sealed class LambdaTooLongRule(RuleParameters? parameters = null) : JavaNodeRule("lambda_expression", "object_creation_expression")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 25;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override JavaRuleMatch? Check(JavaNode node) =>
        (node.Kind == "lambda_expression" || node.NamedChildren.Any(c => c.Kind == "class_body")) && node.EndLine - node.StartLine + 1 is var lines && lines > maximum ? At(node, $"This has {lines} lines, above the maximum of {maximum}. Give it a name in a method or class.") : null;
}
