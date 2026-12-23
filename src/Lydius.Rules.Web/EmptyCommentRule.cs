using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>/* */</c> without a word.
/// </summary>
[LydiusRule(
    "css/empty-comment",
    FindingKind.Sast,
    "Empty comment",
    Severity.Info,
    "/* */ without a word.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-4663",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class EmptyCommentRule() : CssNodeRule("comment")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        node.Text.Trim('/', '*', ' ', '\t', '\r', '\n').Length == 0 && node.Text.Length < 9 ? At(node, "Remove this.") : null;
}
