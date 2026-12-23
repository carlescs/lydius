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

    private static bool Ends(JavaNode statement) => J.IsJump(statement)
        || statement.Kind == "block" && J.Statements(statement) is [.., { } last] && Ends(last)
        || statement.Kind == "if_statement" && statement.Field("alternative") is { } other && Ends(statement.Field("consequence")!) && Ends(other)
        || statement.Kind == "while_statement" && J.Inner(statement.Field("condition")!).Kind == "true" || statement.Kind == "for_statement" && statement.Field("condition") is null
        || statement.Kind == "try_statement" && Ends(statement.Field("body")!) && statement.NamedChildren.Where(c => c.Kind == "catch_clause").All(c => Ends(c.Field("body")!))
        || statement.Kind == "try_with_resources_statement" || statement.Kind == "synchronized_statement" && Ends(statement.Field("body")!)
        || statement.Kind == "expression_statement" && (J.Name(J.Expression(statement)!) is "exit" or "fail" || J.Expression(statement)!.Kind == "switch_expression") || statement.Kind == "switch_expression" || statement.Kind == "do_statement" || statement.Kind == "labeled_statement";
}
