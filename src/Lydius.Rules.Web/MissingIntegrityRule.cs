using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Scripts and stylesheets loaded from an absolute URL (another origin, often a CDN) without an <c>integrity</c> hash:
/// if that server is compromised, the page runs whatever it serves. Relative URLs are the site's own files and are
/// not reported, nor are bound <c>[integrity]</c> attributes or Google Fonts stylesheets, whose content changes with
/// the browser so they cannot have a fixed hash.
/// </summary>
[LydiusRule(
    "html/missing-integrity",
    FindingKind.Sast,
    "Third-party resource without integrity check",
    Severity.Medium,
    "<script> and stylesheet <link> elements that load from an absolute URL without Subresource Integrity (integrity attribute).",
    HelpUri = "https://cwe.mitre.org/data/definitions/353.html",
    Group = "Security",
    IsSecurityHotspot = true)]
public sealed class MissingIntegrityRule : IHtmlRule
{
    /// <summary>Hosts that serve different content to different browsers, where SRI cannot work.</summary>
    private static readonly HashSet<string> VaryingHosts = new(StringComparer.Ordinal) { "fonts.googleapis.com" };

    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var element in tree.Elements())
        {
            ct.ThrowIfCancellationRequested();
            var url = element.TagName switch
            {
                "script" => element.Value("src"),
                "link" when LoadsCode(element) => element.Value("href"),
                _ => null,
            };
            if (url is null || !Urls.IsAbsolute(url) || element.Has("integrity") || Urls.Host(url) is not { } host || VaryingHosts.Contains(host))
            {
                continue;
            }

            yield return new WebRuleMatch(
                element.Tag,
                $"The <{element.TagName}> loads {url} from {host} without an integrity hash, so a compromised or hijacked server can run its own code in this page (CWE-353). Add integrity=\"sha384-…\" and crossorigin=\"anonymous\", or serve the file yourself.");
        }
    }

    private static bool LoadsCode(HtmlElement link)
    {
        var rel = Urls.Tokens(link.Value("rel"));
        return rel.Contains("stylesheet") || rel.Contains("modulepreload")
            || rel.Contains("preload") && link.Value("as")?.ToLowerInvariant() is "script" or "style";
    }
}
