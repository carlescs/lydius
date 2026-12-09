using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>&lt;marquee&gt;</c> and <c>&lt;blink&gt;</c>: text that moves or blinks with no way to pause it, which distracts
/// and is hard to read.
/// </summary>
[LydiusRule(
    "html/distracting-element",
    FindingKind.Sast,
    "Moving or blinking element",
    Severity.Low,
    "<marquee> and <blink> elements, which move or blink without a way to stop them (WCAG 2.2.2).",
    HelpUri = "https://www.w3.org/WAI/WCAG22/Understanding/pause-stop-hide.html",
    Group = "Accessibility")]
public sealed class DistractingElementRule : IHtmlRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var element in tree.Elements().Where(e => e.TagName is "marquee" or "blink"))
        {
            ct.ThrowIfCancellationRequested();
            yield return new WebRuleMatch(
                element.Tag,
                $"<{element.TagName}> moves or blinks and users cannot pause it (WCAG 2.2.2). Show the text still, or use a CSS animation that stops and respects prefers-reduced-motion.");
        }
    }
}
