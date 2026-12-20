using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>&lt;iframe sandbox&gt;</c> allowing both <c>allow-scripts</c> and <c>allow-same-origin</c>: when the frame's
/// page is on this site, its script can reach the frame element through the parent and remove the sandbox, so the
/// sandbox protects nothing. That holds for relative URLs, <c>srcdoc</c> and frames without a <c>src</c>, which share
/// the page's origin. Frames on another origin (an absolute <c>src</c>, or a bound one) are left out: there the
/// combination is the usual way to embed a third-party widget.
/// </summary>
[LydiusRule(
    "html/ineffective-sandbox",
    FindingKind.Sast,
    "Sandbox that can escape itself",
    Severity.Low,
    "Same-origin <iframe>s whose sandbox allows both allow-scripts and allow-same-origin, which lets the frame remove its sandbox.",
    HelpUri = "https://developer.mozilla.org/en-US/docs/Web/HTML/Reference/Elements/iframe#sandbox",
    Group = "Security",
    IsSecurityHotspot = true)]
public sealed class IneffectiveSandboxRule : IHtmlRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var element in tree.Elements())
        {
            ct.ThrowIfCancellationRequested();
            if (element.TagName != "iframe" || element.Attribute("sandbox") is not { } sandbox || element.IsBound("src") || Urls.IsAbsolute(element.Value("src")))
            {
                continue;
            }

            var allowed = Urls.Tokens(sandbox.Value);
            if (allowed.Contains("allow-scripts") && allowed.Contains("allow-same-origin"))
            {
                yield return new WebRuleMatch(
                    sandbox.Node,
                    "This sandbox allows both allow-scripts and allow-same-origin for a page on this site, so the framed page can remove its own sandbox (CWE-693). Drop allow-same-origin, or serve the page from another origin.");
            }
        }
    }
}
