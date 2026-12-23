using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>/** … */</c> comments inside a method, or before another one: <c>javadoc</c> drops them.
/// </summary>
[LydiusRule(
    "java/dangling-javadoc",
    FindingKind.Sast,
    "Javadoc that belongs to nothing",
    Severity.Info,
    "/** … */ comments inside a method, or before another one: javadoc drops them.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-8491",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class DanglingJavadocRule() : JavaNodeRule("block_comment")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Text.StartsWith("/**", StringComparison.Ordinal) && node.Text.Length > 5 && node.Parent is { } parent && (parent.Kind == "block" && J.Sibling(node, 1)?.Kind is not ("class_declaration" or "local_variable_declaration" or "record_declaration" or "interface_declaration" or "enum_declaration") || parent.Kind is "class_body" or "interface_body" && parent.Children.FirstOrDefault(c => c.StartIndex >= node.EndIndex) is { Kind: "block_comment" } next && next.Text.StartsWith("/**", StringComparison.Ordinal)) ? At(node, "javadoc drops it. Write /* … */, or put it before what it describes.") : null;
}
