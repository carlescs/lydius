using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Functions with more independent paths than the maximum.
/// </summary>
[LydiusRule(
    "typescript/cyclomatic-complexity",
    FindingKind.Sast,
    "Cyclomatic complexity",
    Severity.Low,
    "Functions with more independent paths than the maximum.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1541",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum complexity", "The highest number of independent paths a function may have without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 1000)]
public sealed class CyclomaticComplexityRule(RuleParameters? parameters = null) : TypeScriptNodeRule("function_declaration", "function_expression", "arrow_function", "method_definition", "generator_function_declaration")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 15;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Own(node).Count(n => n.Kind is "if_statement" or "for_statement" or "for_in_statement" or "while_statement" or "do_statement" or "switch_case" or "ternary_expression" or "catch_clause" || n.Kind == "binary_expression" && Ts.Op(n) is "&&" or "||" or "??") + 1 is var complexity && complexity > maximum
            ? At(node.Field("name") ?? node, $"This has a cyclomatic complexity of {complexity}, above the maximum of {maximum}. Split it.")
            : null;
}
