using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>// …</c> and <c>/* … */</c> between JSX tags: they appear on the page.
/// </summary>
[LydiusRule(
    "typescript/comment-in-jsx-text",
    FindingKind.Sast,
    "Comment shown as text",
    Severity.Medium,
    "// … and /* … */ between JSX tags: they appear on the page.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6438",
    Group = "React")]
public sealed class CommentInJsxTextRule() : TypeScriptNodeRule("jsx_text")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Text.Trim() is { } text && (text.StartsWith("//", StringComparison.Ordinal) || text.StartsWith("/*", StringComparison.Ordinal) && text.Contains("*/", StringComparison.Ordinal)) ? At(node, "This appears on the page. Put it in braces: {/* … */}.") : null;
}
