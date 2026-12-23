using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// After an <c>if</c> or loop without braces, a line with the same indentation as its body; and a body on the next
/// line that is not indented.
/// </summary>
[LydiusRule(
    "java/misleading-indentation",
    FindingKind.Sast,
    "Statement that looks as if it belongs to the if above",
    Severity.Medium,
    "After an if or loop without braces, a line with the same indentation as its body; and a body on the next line that is not indented.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2681",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class MisleadingIndentationRule() : JavaNodeRule("if_statement", "for_statement", "enhanced_for_statement", "while_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        (node.Field("alternative") ?? node.Field("consequence") ?? node.Field("body")) is { Kind: not ("block" or "if_statement" or ";") } body && body.StartLine > node.StartLine && (J.Sibling(node, 1) is { } next && next.StartLine > body.EndLine && Column(next) == Column(body) && Column(body) > Column(node) || Column(body) <= Column(node) && node.Parent?.Kind != "if_statement") ? At(node, "The indentation says something else than the code. Add braces.") : null;

    private static int Column(JavaNode node) => node.StartIndex - node.Tree.Text.LastIndexOf('\n', Math.Max(0, node.StartIndex - 1)) - 1;
}
