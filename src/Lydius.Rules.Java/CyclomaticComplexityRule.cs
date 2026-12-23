using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Methods with more paths than the maximum: 1, plus 1 for each branch, loop, <c>case</c>, <c>&amp;&amp;</c> and
/// <c>||</c>.
/// </summary>
[LydiusRule(
    "java/cyclomatic-complexity",
    FindingKind.Sast,
    "Method with too many paths",
    Severity.Low,
    "Methods with more paths than the maximum: 1, plus 1 for each branch, loop, case, && and ||.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1541",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum complexity", "The highest cyclomatic complexity a method may have without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 1000)]
public sealed class CyclomaticComplexityRule(RuleParameters? parameters = null) : JavaNodeRule("method_declaration", "constructor_declaration")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 10;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Own(node).Count(n => J.IsLoop(n) || n.Kind is "if_statement" or "ternary_expression" or "catch_clause" || n.Kind == "switch_label" && n.NamedChildren.Any() || n.Kind == "binary_expression" && J.Op(n) is "&&" or "||") + 1 is var paths && paths > maximum ? At(node.Field("name")!, $"This has {paths} paths, above the maximum of {maximum}. Split it.") : null;
}
