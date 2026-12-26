using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Functions with a higher cognitive complexity than the maximum: branches and loops count, more when nested.
/// </summary>
[LydiusRule(
    "go/cognitive-complexity",
    FindingKind.Sast,
    "Function that is hard to follow",
    Severity.Low,
    "Functions with a higher cognitive complexity than the maximum: branches and loops count, more when nested.",
    HelpUri = "https://cwe.mitre.org/data/definitions/1121.html",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum complexity", "The highest cognitive complexity a function may have without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 1000)]
public sealed class CognitiveComplexityRule(RuleParameters? parameters = null) : GoNodeRule("function_declaration", "method_declaration")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 15;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override GoRuleMatch? Check(GoNode node) =>
        node.Field("body") is { } body && Score(body, 0) is var score && score > maximum ? At(node.Field("name")!, $"This has a cognitive complexity of {score}, above the maximum of {maximum}. Return early, or split it.") : null;

    private static int Score(GoNode node, int depth)
    {
        var score = 0;
        foreach (var child in node.NamedChildren)
        {
            var isElseIf = G.IsElseIf(child);
            var nests = child.Kind is "if_statement" or "for_statement" || G.IsSwitch(child);
            if (nests)
            {
                score += isElseIf ? 1 : 1 + depth;
            }
            else if (IsCounted(child, node))
            {
                score++;
            }

            score += Score(child, (nests && !isElseIf) || child.Kind == "func_literal" ? depth + 1 : depth);
        }

        return score;
    }

    /// <summary>An else, a jump to a label, or the first of several equal logical operators.</summary>
    private static bool IsCounted(GoNode node, GoNode parent) => node.Kind switch
    {
        "goto_statement" => true,
        "break_statement" or "continue_statement" => node.NamedChildren.Any(),
        "binary_expression" => G.Op(node) is "&&" or "||" && !(parent.Kind == "binary_expression" && G.Op(parent) == G.Op(node)),
        _ => parent.Kind == "if_statement" && node.Equals(parent.Field("alternative")),
    };
}
