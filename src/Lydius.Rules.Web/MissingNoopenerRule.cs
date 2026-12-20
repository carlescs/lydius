using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Links and forms that open another site in a new tab (<c>target="_blank"</c>) without <c>rel="noopener"</c> or
/// <c>noreferrer</c>: in browsers that do not imply it, the opened page gets <c>window.opener</c> and can send this tab
/// to a phishing page (reverse tabnabbing). Only absolute URLs are reported (relative ones are the site's own pages),
/// and not when <c>rel</c> or the URL is bound in a template.
/// </summary>
[LydiusRule(
    "html/missing-noopener",
    FindingKind.Sast,
    "target=\"_blank\" without rel=\"noopener\"",
    Severity.Low,
    "Links and forms opening an absolute URL in a new tab without rel=\"noopener\" or rel=\"noreferrer\" (reverse tabnabbing).",
    HelpUri = "https://cwe.mitre.org/data/definitions/1022.html",
    Group = "Security",
    IsSecurityHotspot = true)]
public sealed class MissingNoopenerRule : IHtmlRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var element in tree.Elements())
        {
            ct.ThrowIfCancellationRequested();
            var url = element.TagName switch
            {
                "a" or "area" => element.Value("href"),
                "form" => element.Value("action"),
                _ => null,
            };
            if (!Urls.IsAbsolute(url) || !string.Equals(element.Value("target"), "_blank", StringComparison.OrdinalIgnoreCase)
                || element.IsBound("rel") || element.IsBound("target"))
            {
                continue;
            }

            var rel = Urls.Tokens(element.Value("rel"));
            if (!rel.Contains("noopener") && !rel.Contains("noreferrer"))
            {
                yield return new WebRuleMatch(
                    element.Tag,
                    $"The <{element.TagName}> opens {url!.Trim()} in a new tab without rel=\"noopener\", so that page can reach this one through window.opener and redirect it (CWE-1022). Add rel=\"noopener noreferrer\".");
            }
        }
    }
}
