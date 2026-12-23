using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Labels that no <c>break</c> or <c>continue</c> names.
/// </summary>
[LydiusRule(
    "java/unused-label",
    FindingKind.Sast,
    "Unused label",
    Severity.Low,
    "Labels that no break or continue names.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1065",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class UnusedLabelRule() : JavaNodeRule("labeled_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.NamedChildren.FirstOrDefault() is { Kind: "identifier" } name && !node.Descendants().Any(n => n.Kind is "break_statement" or "continue_statement" && n.NamedChildren.FirstOrDefault()?.Text == name.Text) ? At(name, "Nothing jumps to it. Remove it.") : null;
}
