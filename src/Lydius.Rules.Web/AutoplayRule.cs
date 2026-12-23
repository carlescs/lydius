using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>&lt;audio&gt;</c> and <c>&lt;video&gt;</c> with <c>autoplay</c> and without <c>muted</c> (WCAG 1.4.2).
/// </summary>
[LydiusRule(
    "html/autoplay",
    FindingKind.Sast,
    "Sound that starts by itself",
    Severity.Low,
    "<audio> and <video> with autoplay and without muted (WCAG 1.4.2).",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-7929",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class AutoplayRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.TagName is "audio" or "video" && element.Attribute("autoplay") is { } attribute && !element.Has("muted") ? At(attribute.Node, "Screen reader users cannot hear anything else. Remove autoplay, or add muted.") : null;
}
