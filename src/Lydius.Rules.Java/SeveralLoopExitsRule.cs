using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Loops with more than one <c>break</c> or <c>continue</c>.
/// </summary>
[LydiusRule(
    "java/several-loop-exits",
    FindingKind.Sast,
    "Loop with several exits",
    Severity.Info,
    "Loops with more than one break or continue.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-135",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class SeveralLoopExitsRule() : JavaNodeRule("for_statement", "enhanced_for_statement", "while_statement", "do_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        Jumps(node.Field("body")!) > 1 ? At(node, "Readers have to follow each exit. Move the body to a method.") : null;

    private static int Jumps(JavaNode node) => node.NamedChildren.Sum(c => c.Kind switch
    {
        "break_statement" or "continue_statement" => 1,
        "switch_expression" or "lambda_expression" or "class_body" => 0,
        _ => J.IsLoop(c) ? 0 : Jumps(c),
    });
}
