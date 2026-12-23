using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Assignments to the counter of a <c>for</c> loop inside it.
/// </summary>
[LydiusRule(
    "java/loop-counter-changed",
    FindingKind.Sast,
    "Loop counter changed in the body",
    Severity.Low,
    "Assignments to the counter of a for loop inside it.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-127",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class LoopCounterChangedRule() : JavaNodeRule("for_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("init") is { Kind: "local_variable_declaration" } init && init.Fields("declarator").Select(d => d.Field("name")!.Text).ToList() is { Count: > 0 } counters && node.Fields("update").Any() && node.Field("body")!.Descendants("identifier").FirstOrDefault(i => counters.Contains(i.Text) && J.IsWritten(i)) is { } changed ? At(changed, "Readers expect the header to say how often a for runs. Use while.") : null;
}
