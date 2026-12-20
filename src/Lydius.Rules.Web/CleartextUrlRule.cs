using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Pages that load content or send forms over plain HTTP. Active content (scripts, stylesheets, frames, objects) and form
/// targets are Medium: whoever sits on the network can change the page or read what users type. Images and media are
/// Low: they can be read or swapped, not run. Links (<c>&lt;a href&gt;</c>) are navigation, not loaded content, and are
/// not reported, nor are URLs to this machine (<c>localhost</c>, <c>127.0.0.1</c>).
/// </summary>
[LydiusRule(
    "html/cleartext-url",
    FindingKind.Sast,
    "Resource loaded over HTTP",
    Severity.Medium,
    "Scripts, stylesheets, frames, form targets and media loaded or sent over plain http:// URLs.",
    HelpUri = "https://cwe.mitre.org/data/definitions/319.html",
    Group = "Security",
    IsSecurityHotspot = true)]
public sealed class CleartextUrlRule : IHtmlRule
{
    /// <summary>The <c>link</c> relations that load what they point to.</summary>
    private static readonly HashSet<string> LoadingRelations = new(StringComparer.Ordinal)
    {
        "stylesheet", "preload", "modulepreload", "prefetch", "icon", "apple-touch-icon", "manifest",
    };

    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var element in tree.Elements())
        {
            ct.ThrowIfCancellationRequested();
            foreach (var (attribute, what, severity) in Targets(element))
            {
                if (element.Attribute(attribute) is { } found && Urls.IsCleartext(found.Value))
                {
                    yield return new WebRuleMatch(
                        found.Node,
                        $"The <{element.TagName}> {what} over plain HTTP ({found.Value!.Trim()}), so anyone on the network can read or change it (CWE-319). Use https://.",
                        severity);
                }
            }
        }
    }

    private static IEnumerable<(string Attribute, string What, Severity Severity)> Targets(HtmlElement element)
    {
        switch (element.TagName)
        {
            case "script" or "iframe" or "frame" or "embed":
                yield return ("src", "loads code", Severity.Medium);
                break;
            case "object":
                yield return ("data", "loads code", Severity.Medium);
                break;
            case "link" when Urls.Tokens(element.Value("rel")).Overlaps(LoadingRelations):
                yield return ("href", "loads a resource", Severity.Medium);
                break;
            case "form":
                yield return ("action", "sends its data", Severity.Medium);
                break;
            case "button" or "input":
                yield return ("formaction", "sends its form's data", Severity.Medium);
                if (element.TagName == "input")
                {
                    yield return ("src", "loads an image", Severity.Low);
                }

                break;
            case "img" or "audio" or "video" or "source" or "track":
                yield return ("src", "loads media", Severity.Low);
                yield return ("poster", "loads an image", Severity.Low);
                break;
        }
    }
}
