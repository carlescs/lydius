using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Assignments of a variable or field to itself.
/// </summary>
[LydiusRule(
    "java/self-assignment",
    FindingKind.Sast,
    "Variable assigned to itself",
    Severity.Medium,
    "Assignments of a variable or field to itself.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1656",
    Group = "Reliability")]
public sealed class SelfAssignmentRule() : JavaNodeRule("assignment_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Op(node) == "=" && J.Same(node.Field("left"), node.Field("right")) && J.IsPure(node.Field("left")!))
        {
            return At(node, node.Field("left")!.Kind == "identifier" ? "This does nothing. A this. may be missing." : "This does nothing. Assign something else, or remove it.");
        }

        return null;
    }
}
