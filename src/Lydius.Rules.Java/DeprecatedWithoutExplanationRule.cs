using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>@Deprecated</c> elements without a <c>@deprecated</c> tag in their Javadoc.
/// </summary>
[LydiusRule(
    "java/deprecated-without-explanation",
    FindingKind.Sast,
    "@Deprecated without a word why",
    Severity.Info,
    "@Deprecated elements without a @deprecated tag in their Javadoc.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1123",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class DeprecatedWithoutExplanationRule() : JavaNodeRule("method_declaration", "class_declaration", "field_declaration", "interface_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Annotation(node, "Deprecated") is { } annotation && J.Element(annotation, "since") is null && J.Element(annotation, "forRemoval") is null && !(node.Parent?.Children.TakeWhile(c => !c.Equals(node)).LastOrDefault() is { Kind: "block_comment" } comment && comment.Text.Contains("@deprecated", StringComparison.Ordinal)) ? At(annotation, "Say what to use instead, in a @deprecated tag.") : null;
}
