using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Functions whose control flow is hard to read: cognitive complexity above the maximum (nested functions are
/// measured on their own).
/// </summary>
[LydiusRule(
    "typescript/cognitive-complexity",
    FindingKind.Sast,
    "Cognitive complexity",
    Severity.Low,
    "Functions whose control flow is hard to read: cognitive complexity above the maximum (nested functions are measured on their own).",
    HelpUri = "https://www.sonarsource.com/docs/CognitiveComplexity.pdf",
    Group = "Maintainability",
    IsCodeSmell = true)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum cognitive complexity", "The highest cognitive complexity (how hard the control flow is to read) a function may have without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 1000)]
public sealed class CognitiveComplexityRule(RuleParameters? parameters = null) : TypeScriptNodeRule("function_declaration", "function_expression", "arrow_function", "method_definition", "generator_function_declaration")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 15;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Ts.IsInTest(node) || node.Field("body") is not { } body)
        {
            return null;
        }

        return Score(body, 0) is var complexity && complexity > maximum
            ? At(node.Field("name") ?? node, $"This has a cognitive complexity of {complexity}, above the maximum of {maximum}. Return early, or move parts to functions of their own.")
            : null;
    }

    /// <summary>One point for each break in the flow, plus one for each level it is nested in; nested functions are measured on their own.</summary>
    private static int Score(TsNode node, int nesting)
    {
        if (Calls.IsFunction(node))
        {
            return 0;
        }

        var isIf = node.Kind == "if_statement" && !IsElseIf(node);
        var isNesting = node.Kind is "ternary_expression" or "switch_statement" or "for_statement" or "for_in_statement" or "while_statement" or "do_statement" or "catch_clause";
        return Own(node, nesting) + node.NamedChildren.Sum(child => Score(child, isNesting || isIf && child.Kind is not ("else_clause" or "parenthesized_expression") ? nesting + 1 : nesting));
    }

    private static bool IsElseIf(TsNode statement) => statement.Parent?.Kind == "else_clause";

    private static int Own(TsNode node, int nesting) => node.Kind switch
    {
        "if_statement" => IsElseIf(node) ? 1 : 1 + nesting,
        "ternary_expression" or "switch_statement" or "for_statement" or "for_in_statement" or "while_statement" or "do_statement" or "catch_clause" => 1 + nesting,
        "else_clause" => node.NamedChildren.Any(c => c.Kind == "if_statement") ? 0 : 1,
        "break_statement" or "continue_statement" => node.NamedChildren.Any() ? 1 : 0,
        "binary_expression" => Ts.Op(node) is "&&" or "||" && !(node.Parent is { Kind: "binary_expression" } parent && Ts.Op(parent) == Ts.Op(node)) ? 1 : 0,
        _ => 0,
    };
}
