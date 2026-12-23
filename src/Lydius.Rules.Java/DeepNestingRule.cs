using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>if</c>, loops, <c>switch</c> and <c>try</c> nested deeper than the maximum.
/// </summary>
[LydiusRule(
    "java/deep-nesting",
    FindingKind.Sast,
    "Statements nested too deep",
    Severity.Low,
    "if, loops, switch and try nested deeper than the maximum.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-134",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum depth", "The deepest nesting that is not reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 50)]
public sealed class DeepNestingRule(RuleParameters? parameters = null) : JavaNodeRule("if_statement", "for_statement", "enhanced_for_statement", "while_statement", "do_statement", "switch_expression", "try_statement", "try_with_resources_statement")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 3;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override JavaRuleMatch? Check(JavaNode node) =>
        !IsElseIf(node) && node.Ancestors().TakeWhile(a => a.Kind is not ("method_declaration" or "lambda_expression" or "constructor_declaration" or "class_body")).Count(a => (a.Kind is "if_statement" or "switch_expression" or "try_statement" or "try_with_resources_statement" || J.IsLoop(a)) && !IsElseIf(a)) == maximum ? At(node, $"This is nested deeper than {maximum} levels. Return early, or move it to a method.") : null;

    private static bool IsElseIf(JavaNode node) => node.Kind == "if_statement" && node.Parent is { Kind: "if_statement" } parent && node.Equals(parent.Field("alternative"));
}
