using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>for (int i = 0; i &lt; 10; j++)</c>: the condition never changes.
/// </summary>
[LydiusRule(
    "java/loop-updates-other-variable",
    FindingKind.Sast,
    "Loop that updates another variable",
    Severity.Medium,
    "for (int i = 0; i < 10; j++): the condition never changes.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1994",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class LoopUpdatesOtherVariableRule() : JavaNodeRule("for_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Fields("update").ToList() is { Count: > 0 } updates && node.Field("condition") is { Kind: "binary_expression" } condition && condition.Descendants("identifier").Select(i => i.Text).ToHashSet(StringComparer.Ordinal) is { Count: > 0 } used && !condition.Descendants("method_invocation").Any() && updates.TrueForAll(u => u.Kind == "update_expression" && u.NamedChildren.FirstOrDefault() is { Kind: "identifier" } name && !used.Contains(name.Text)) && !node.Field("body")!.Descendants("identifier").Any(i => used.Contains(i.Text) && J.IsWritten(i)) && node.Field("init") is not null ? At(updates[0], "The condition does not use this, so it never changes.") : null;
}
