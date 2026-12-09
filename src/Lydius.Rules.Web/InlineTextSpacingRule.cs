using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Inline <c>style</c> attributes that set <c>line-height</c>, <c>letter-spacing</c> or <c>word-spacing</c> with
/// <c>!important</c>: users who need wider spacing to read (dyslexia, low vision) cannot override them, since an inline
/// <c>!important</c> beats their own styles. As in axe-core, stylesheets are not checked.
/// </summary>
[LydiusRule(
    "html/inline-text-spacing",
    FindingKind.Sast,
    "Text spacing locked inline",
    Severity.Low,
    "style attributes with line-height, letter-spacing or word-spacing marked !important (WCAG 1.4.12).",
    HelpUri = "https://www.w3.org/WAI/WCAG22/Understanding/text-spacing.html",
    Group = "Accessibility")]
public sealed class InlineTextSpacingRule : IHtmlRule
{
    private static readonly HashSet<string> SpacingProperties = new(StringComparer.OrdinalIgnoreCase) { "line-height", "letter-spacing", "word-spacing" };

    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var element in tree.Elements())
        {
            ct.ThrowIfCancellationRequested();
            if (element.Attribute("style") is not { Value: { } style } attribute)
            {
                continue;
            }

            var locked = style.Split(';')
                .Select(d => d.Split(':', 2))
                .Where(d => d.Length == 2 && SpacingProperties.Contains(d[0].Trim())
                    && d[1].Replace(" ", string.Empty, StringComparison.Ordinal).EndsWith("!important", StringComparison.OrdinalIgnoreCase))
                .Select(d => d[0].Trim().ToLowerInvariant())
                .FirstOrDefault();
            if (locked is not null)
            {
                yield return new WebRuleMatch(
                    attribute.Node,
                    $"This inline style sets {locked} with !important, so users cannot widen the spacing to read the text (WCAG 1.4.12). Drop !important or move the style to a stylesheet.");
            }
        }
    }
}
