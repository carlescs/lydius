using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Rules and <c>@media</c>/<c>@supports</c> blocks with nothing in their braces: left over after an edit, they only add
/// noise. A block holding a comment is not empty: it is often a placeholder on purpose.
/// </summary>
[LydiusRule(
    "css/empty-rule",
    FindingKind.Sast,
    "Empty CSS rule",
    Severity.Low,
    "Rules and @media or @supports blocks with no declarations, nested rules or comments.",
    HelpUri = "https://developer.mozilla.org/en-US/docs/Web/CSS/CSS_syntax/Syntax#css_rulesets",
    Group = "Maintainability")]
public sealed class EmptyBlockRule : ICssRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var block in tree.Root.Descendants("block"))
        {
            ct.ThrowIfCancellationRequested();
            if (block.Parent is { Kind: "rule_set" or "media_statement" or "supports_statement" } owner
                && !block.IsError && !block.NamedChildren.Any() && block.Text.StartsWith('{') && block.Text.EndsWith('}'))
            {
                yield return new WebRuleMatch(owner, $"{Head(owner)} has an empty block. Remove it, or add what it was meant to hold.");
            }
        }
    }

    private static string Head(WebNode owner)
    {
        var text = owner.Text;
        var brace = text.IndexOf('{', StringComparison.Ordinal);
        return string.Join(' ', (brace < 0 ? text : text[..brace]).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
