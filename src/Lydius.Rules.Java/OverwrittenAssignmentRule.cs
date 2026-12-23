using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Local variables that get a value in two statements in a row, the first of which nothing reads.
/// </summary>
[LydiusRule(
    "java/overwritten-assignment",
    FindingKind.Sast,
    "Value that is never read",
    Severity.Low,
    "Local variables that get a value in two statements in a row, the first of which nothing reads.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1854",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class OverwrittenAssignmentRule() : JavaNodeRule("expression_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Expression(node) is { Kind: "assignment_expression" } assignment && J.Op(assignment) == "=" && assignment.Field("left") is { Kind: "identifier" } name && J.VariableOf(name) is { IsField: false } && !assignment.Field("right")!.Descendants("identifier").Append(assignment.Field("right")!).Any(i => i.Text == name.Text) && (J.Sibling(node, -1) is { Kind: "expression_statement" } before && J.Expression(before) is { Kind: "assignment_expression" } first && J.Op(first) == "=" && first.Field("left")?.Text == name.Text && !J.IsLiteral(first.Field("right")) || J.Sibling(node, -1) is { Kind: "local_variable_declaration" } declaration && declaration.Fields("declarator").Any(d => d.Field("name")?.Text == name.Text && d.Field("value") is { } value && !J.IsLiteral(value) && !J.IsPure(value)))
            ? At(node, $"The value that {name.Text} had is never read. Remove the first one.") : null;
}
