using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Cases with statements that do not end with <c>break</c>, <c>return</c>, <c>throw</c> or <c>continue</c>, nor have
/// a comment about it.
/// </summary>
[LydiusRule(
    "java/switch-fall-through",
    FindingKind.Sast,
    "Case that runs into the next",
    Severity.Medium,
    "Cases with statements that do not end with break, return, throw or continue, nor have a comment about it.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-128",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class SwitchFallThroughRule() : JavaNodeRule("switch_block_statement_group")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Statements(node) is { Count: > 0 } statements && J.Sibling(node, 1) is { } next && !Ends(statements[^1]) && !node.Descendants().Any(J.IsComment) && node.Parent!.Children.FirstOrDefault(c => J.IsComment(c) && c.StartIndex > node.StartIndex && c.StartIndex < next.StartIndex) is null && !next.NamedChildren.Any(J.IsComment) ? At(next, "The case before runs into this one. Add a break, or a comment that says it is meant.") : null;

    private static bool Ends(JavaNode? statement) => statement is not null && (J.IsJump(statement) || statement.Kind switch
    {
        "block" => Ends(J.Statements(statement).LastOrDefault()),
        "if_statement" => Ends(statement.Field("consequence")) && Ends(statement.Field("alternative")),
        "while_statement" => J.Inner(statement.Field("condition")!).Kind == "true",
        "for_statement" => statement.Field("condition") is null,
        "try_statement" => Ends(statement.Field("body")) && statement.NamedChildren.Where(c => c.Kind == "catch_clause").All(c => Ends(c.Field("body"))),
        "synchronized_statement" => Ends(statement.Field("body")),
        "expression_statement" => J.Expression(statement) is { } expression && (J.Name(expression) is "exit" or "fail" || expression.Kind == "switch_expression"),
        "try_with_resources_statement" or "switch_expression" or "do_statement" or "labeled_statement" => true,
        _ => false,
    });
}
