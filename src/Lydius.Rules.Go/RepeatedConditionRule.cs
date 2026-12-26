using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// else if and case conditions that an earlier branch already tested, so the later one never runs.
/// </summary>
[LydiusRule(
    "go/repeated-condition",
    FindingKind.Sast,
    "Condition that was tested before",
    Severity.Medium,
    "else if and case conditions that an earlier branch already tested, so the later one never runs.",
    HelpUri = "https://cwe.mitre.org/data/definitions/570.html",
    Group = "Reliability")]
public sealed class RepeatedConditionRule() : GoNodeRule("if_statement", "expression_switch_statement")
{
    protected override GoRuleMatch? Check(GoNode node)
    {
        if (node.Kind == "if_statement")
        {
            for (var branch = node; G.IsElseIf(branch); branch = branch.Parent!)
            {
                var before = branch.Parent!;
                if (node.Field("initializer") is null && G.Same(before.Field("condition"), node.Field("condition")) && G.IsPure(node.Field("condition")!) && !IsDeclaredBetween(before, node))
                {
                    return At(node.Field("condition")!, $"Line {before.Field("condition")!.StartLine} tests the same, so this never runs.");
                }
            }

            return null;
        }

        var conditions = node.NamedChildren.Where(c => c.Kind == "expression_case").SelectMany(c => G.Items(c.Field("value"))).ToList();
        return conditions.Where((c, i) => G.IsPure(c) && conditions.Take(i).Any(p => G.Same(p, c))).FirstOrDefault() is { } repeated ? At(repeated, "An earlier case tests the same, so this never runs.") : null;
    }

    /// <summary>Whether a branch in between declares variables: <c>else if err := g(); …</c> gives a name a new value.</summary>
    private static bool IsDeclaredBetween(GoNode first, GoNode last)
    {
        for (var branch = last.Parent!; !branch.Equals(first); branch = branch.Parent!)
        {
            if (branch.Field("initializer") is not null)
            {
                return true;
            }
        }

        return false;
    }
}
