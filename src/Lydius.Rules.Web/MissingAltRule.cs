using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Images without a text alternative: <c>&lt;img&gt;</c> and <c>&lt;input type="image"&gt;</c> with no <c>alt</c>
/// attribute, written or bound. Screen readers read the file name instead. An empty <c>alt=""</c> is fine (decorative
/// images), and so are images hidden from assistive technology (<c>aria-hidden="true"</c>, <c>role="presentation"</c>
/// or <c>"none"</c>).
/// </summary>
[LydiusRule(
    "html/missing-alt",
    FindingKind.Sast,
    "Image without alt text",
    Severity.Low,
    "<img> and <input type=\"image\"> elements without an alt attribute (WCAG 1.1.1).",
    HelpUri = "https://www.w3.org/WAI/WCAG22/Understanding/non-text-content.html",
    Group = "Accessibility")]
public sealed class MissingAltRule : IHtmlRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var element in tree.Elements())
        {
            ct.ThrowIfCancellationRequested();
            var isImage = element.TagName == "img"
                || element.TagName == "input" && string.Equals(element.Value("type"), "image", StringComparison.OrdinalIgnoreCase);
            if (isImage && !element.Has("alt") && !IsHidden(element))
            {
                yield return new WebRuleMatch(
                    element.Tag,
                    $"The <{element.TagName}> has no alt attribute, so screen readers announce its file name (WCAG 1.1.1). Describe the image in alt, or use alt=\"\" if it is decorative.");
            }
        }
    }

    private static bool IsHidden(HtmlElement element) =>
        string.Equals(element.Value("aria-hidden"), "true", StringComparison.OrdinalIgnoreCase)
        || element.Value("role")?.ToLowerInvariant() is "presentation" or "none";
}
