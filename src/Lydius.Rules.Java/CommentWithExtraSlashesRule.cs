using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>/// text</c>: Java 23 reads it as Markdown documentation.
/// </summary>
[LydiusRule(
    "java/comment-with-extra-slashes",
    FindingKind.Sast,
    "Comment that starts with three slashes or more",
    Severity.Info,
    "/// text: Java 23 reads it as Markdown documentation.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-7476",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class CommentWithExtraSlashesRule() : JavaNodeRule("line_comment")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Text.StartsWith("///", StringComparison.Ordinal) && node.Text.Trim('/', ' ').Length > 0 && J.Sibling(node, 1) is not null && !node.Text.EndsWith("//", StringComparison.Ordinal) && node.Ancestors().Any(a => a.Kind == "block") ? At(node, "Java 23 reads this as documentation. Write // …") : null;
}
