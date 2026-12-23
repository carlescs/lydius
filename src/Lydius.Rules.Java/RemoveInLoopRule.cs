using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>for (int i = 0; i &lt; list.size(); i++) { list.remove(i); }</c>: the next element is skipped.
/// </summary>
[LydiusRule(
    "java/remove-in-loop",
    FindingKind.Sast,
    "List.remove in a counting loop",
    Severity.Medium,
    "for (int i = 0; i < list.size(); i++) { list.remove(i); }: the next element is skipped.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5413",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class RemoveInLoopRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "remove" && J.Args(node) is [{ Kind: "identifier" } index] && J.IsList(J.Receiver(node)) && node.Ancestors().FirstOrDefault(J.IsLoop) is { Kind: "for_statement" } loop && loop.Fields("update").Any(u => u.Text == $"{index.Text}++" || u.Text == $"++{index.Text}") && !loop.Field("body")!.Descendants("update_expression").Any(u => u.Text.Contains("--", StringComparison.Ordinal)) && !J.IsJump(J.Sibling(node.Parent!, 1)) ? At(node, "The element after this one is skipped. Use removeIf.") : null;
}
