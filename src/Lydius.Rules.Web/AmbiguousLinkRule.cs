using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Two links with the same text and different targets (WCAG 2.4.4).
/// </summary>
[LydiusRule(
    "html/ambiguous-link",
    FindingKind.Sast,
    "Same link text for different pages",
    Severity.Info,
    "Two links with the same text and different targets (WCAG 2.4.4).",
    HelpUri = "https://www.w3.org/WAI/WCAG22/Understanding/link-purpose-in-context.html",
    Group = "Accessibility",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class AmbiguousLinkRule : IHtmlRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        return tree.Elements()
            .Where(e => e.TagName == "a" && e.Value("href") is { Length: > 0 } href && !Html.IsDynamic(href) && !Accessibility.HasNamingAttribute(e) && !Html.IsDynamic(Html.Text(e)) && Html.Text(e).Length > 0)
            .GroupBy(Html.Text, StringComparer.OrdinalIgnoreCase)
            .SelectMany(g => g.Where(e => e.Value("href") != g.First().Value("href")))
            .Select(e => new WebRuleMatch(e.Tag, $"Another link with the text {Html.Text(e)} goes elsewhere. Say in the text, or in aria-label, where this goes."));
    }
}
