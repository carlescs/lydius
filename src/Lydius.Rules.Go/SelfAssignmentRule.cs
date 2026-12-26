using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Assignments of a variable or field to itself.
/// </summary>
[LydiusRule(
    "go/self-assignment",
    FindingKind.Sast,
    "Assignment to itself",
    Severity.Medium,
    "Assignments of a variable or field to itself.",
    HelpUri = "https://cwe.mitre.org/data/definitions/480.html",
    Group = "Reliability")]
public sealed class SelfAssignmentRule() : GoNodeRule("assignment_statement")
{
    protected override GoRuleMatch? Check(GoNode node)
    {
        if (G.Op(node) is not (null or "="))
        {
            return null;
        }

        var (left, right) = (G.Items(node.Field("left")), G.Items(node.Field("right")));
        return left.Count == right.Count && left.Zip(right).Any(p => G.Same(p.First, p.Second) && p.First.Text != "_" && G.IsPure(p.First)) ? At(node, "This changes nothing. One of the sides is a mistake.") : null;
    }
}
