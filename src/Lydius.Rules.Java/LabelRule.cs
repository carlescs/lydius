using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Labeled statements.
/// </summary>
[LydiusRule(
    "java/label",
    FindingKind.Sast,
    "Label",
    Severity.Info,
    "Labeled statements.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1119",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class LabelRule() : JavaNodeRule("labeled_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        At(node, "Labels are hard to follow. Move the inner loop to a method.");
}
