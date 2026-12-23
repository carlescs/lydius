using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Methods with a higher cognitive complexity than the maximum: branches and loops count, more when nested.
/// </summary>
[LydiusRule(
    "java/cognitive-complexity",
    FindingKind.Sast,
    "Method that is hard to follow",
    Severity.Low,
    "Methods with a higher cognitive complexity than the maximum: branches and loops count, more when nested.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3776",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum complexity", "The highest cognitive complexity a method may have without being reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 1000)]
public sealed class CognitiveComplexityRule(RuleParameters? parameters = null) : JavaNodeRule("method_declaration", "constructor_declaration")
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 15;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("body") is { } body && Score(body, 0) is var score && score > maximum ? At(node.Field("name")!, $"This has a cognitive complexity of {score}, above the maximum of {maximum}. Return early, or split it.") : null;

    private static int Score(JavaNode node, int depth)
    {
        var score = 0;
        foreach (var child in node.NamedChildren)
        {
            var isElseIf = child.Kind == "if_statement" && node.Kind == "if_statement" && child.Equals(node.Field("alternative"));
            var nests = J.IsLoop(child) || child.Kind is "if_statement" or "switch_expression" or "catch_clause" or "ternary_expression";
            if (nests)
            {
                score += isElseIf ? 1 : 1 + depth;
            }
            else if (IsCounted(child, node))
            {
                score++;
            }

            score += Score(child, (nests && !isElseIf) || child.Kind == "lambda_expression" ? depth + 1 : depth);
        }

        return score;
    }

    /// <summary>An else, a jump to a label, or the first of several equal logical operators.</summary>
    private static bool IsCounted(JavaNode node, JavaNode parent) => node.Kind switch
    {
        "break_statement" or "continue_statement" when node.NamedChildren.Any() => true,
        "binary_expression" when J.Op(node) is "&&" or "||" && !(parent.Kind == "binary_expression" && J.Op(parent) == J.Op(node)) => true,
        _ => parent.Kind == "if_statement" && node.Equals(parent.Field("alternative")),
    };
}
