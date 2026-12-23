using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>@Ignore</c> and <c>@Disabled</c> without a text.
/// </summary>
[LydiusRule(
    "java/ignored-test",
    FindingKind.Sast,
    "Skipped test without a reason",
    Severity.Low,
    "@Ignore and @Disabled without a text.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1607",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class IgnoredTestRule() : JavaNodeRule("method_declaration", "class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Annotation(node, "Ignore", "Disabled") is { Kind: "marker_annotation" } annotation && (node.Kind == "class_declaration" || J.IsTest(node)) ? At(annotation, "Say why it is skipped, so someone can turn it on again.") : null;
}
