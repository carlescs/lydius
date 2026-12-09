using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>&lt;iframe&gt;</c>s without a <c>title</c> (or <c>aria-label</c>, <c>aria-labelledby</c>), written or bound:
/// screen readers list frames by their title, so users cannot tell an embedded map from an ad. Frames hidden from
/// assistive technology are left out.
/// </summary>
[LydiusRule(
    "html/missing-frame-title",
    FindingKind.Sast,
    "Frame without a title",
    Severity.Low,
    "<iframe> elements without a title, aria-label or aria-labelledby (WCAG 4.1.2).",
    HelpUri = "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value.html",
    Group = "Accessibility")]
public sealed class MissingFrameTitleRule : IHtmlRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var element in tree.Elements())
        {
            ct.ThrowIfCancellationRequested();
            if (element.TagName is "iframe" or "frame"
                && !HasName(element, "title") && !HasName(element, "aria-label") && !element.Has("aria-labelledby")
                && !string.Equals(element.Value("aria-hidden"), "true", StringComparison.OrdinalIgnoreCase)
                && element.Value("role")?.ToLowerInvariant() is not ("presentation" or "none"))
            {
                yield return new WebRuleMatch(
                    element.Tag,
                    $"This <{element.TagName}> has no title, so screen readers cannot tell users what it shows (WCAG 4.1.2). Add a title that describes its content.");
            }
        }
    }

    /// <summary>Bound, or written and not blank.</summary>
    private static bool HasName(HtmlElement element, string name) =>
        element.IsBound(name) || !string.IsNullOrWhiteSpace(element.Value(name));
}
