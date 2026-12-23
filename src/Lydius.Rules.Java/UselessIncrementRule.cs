using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>i = i++</c> and <c>return i++</c> for a local variable: the new value is never used.
/// </summary>
[LydiusRule(
    "java/useless-increment",
    FindingKind.Sast,
    "Increment that is lost",
    Severity.Medium,
    "i = i++ and return i++ for a local variable: the new value is never used.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2123",
    Group = "Reliability")]
public sealed class UselessIncrementRule() : JavaNodeRule("update_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Text.EndsWith("++", StringComparison.Ordinal) || node.Text.EndsWith("--", StringComparison.Ordinal))
        {
            return node.NamedChildren.FirstOrDefault() is { Kind: "identifier" } name && (J.Outer(node) is { Kind: "assignment_expression" } assignment && J.Op(assignment) == "=" && J.Same(assignment.Field("left"), name) || J.Outer(node)?.Kind == "return_statement" && J.VariableOf(name) is { IsField: false }) ? At(node, "The new value is lost. Use the variable alone, or ++ before it.") : null;
        }

        return null;
    }
}
