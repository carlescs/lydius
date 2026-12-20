using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>javascript:</c> URLs in links, frames and forms (<c>href</c>, <c>src</c>, <c>action</c>, <c>formaction</c>,
/// <c>data</c>): inline script that a Content Security Policy without <c>'unsafe-inline'</c> blocks, and a habit that
/// turns into XSS as soon as part of the URL comes from data. Bound URLs are not reported: Angular sanitizes them.
/// </summary>
[LydiusRule(
    "html/javascript-url",
    FindingKind.Sast,
    "javascript: URL",
    Severity.Low,
    "href, src, action and formaction attributes holding javascript: URLs (inline script, blocked by a strict CSP).",
    HelpUri = "https://developer.mozilla.org/en-US/docs/Web/URI/Reference/Schemes/javascript",
    Group = "Security",
    IsSecurityHotspot = true)]
public sealed class JavaScriptUrlRule : IHtmlRule
{
    private static readonly string[] UrlAttributes = ["href", "src", "action", "formaction", "data"];

    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var element in tree.Elements())
        {
            ct.ThrowIfCancellationRequested();
            foreach (var name in UrlAttributes)
            {
                if (element.Attribute(name) is { Value: { } value } attribute && IsJavaScript(value))
                {
                    yield return new WebRuleMatch(
                        attribute.Node,
                        $"The <{element.TagName}> runs script from its {name} ({Shorten(value)}): a Content Security Policy without 'unsafe-inline' blocks it, and it becomes XSS once data reaches the URL. Use a <button> with an event listener instead.");
                }
            }
        }
    }

    /// <summary>Browsers ignore leading spaces and control characters, and tabs and newlines inside the scheme.</summary>
    private static bool IsJavaScript(string value)
    {
        var scheme = new string(value.TrimStart().Where(c => c is not ('\t' or '\n' or '\r')).Take(11).ToArray());
        return scheme.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase);
    }

    private static string Shorten(string value)
    {
        var text = value.Trim();
        return text.Length <= 40 ? text : text[..40] + "…";
    }
}
