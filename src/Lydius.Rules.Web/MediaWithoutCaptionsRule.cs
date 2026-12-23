using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>&lt;video&gt;</c> without a <c>&lt;track kind="captions"&gt;</c> (WCAG 1.2.2). Muted videos are left out.
/// </summary>
[LydiusRule(
    "html/media-without-captions",
    FindingKind.Sast,
    "Video without captions",
    Severity.Low,
    "<video> without a <track kind=\"captions\"> (WCAG 1.2.2). Muted videos are left out.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-4084",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class MediaWithoutCaptionsRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.TagName == "video" && !element.Has("muted") && !Accessibility.IsHidden(element) && !element.Descendants().Any(e => e.TagName == "track" && e.Value("kind")?.ToLowerInvariant() is null or "captions" or "subtitles" || !Html.IsStandard(e)) ? At(element.Tag, "Deaf people miss what is said. Add <track kind=\"captions\">.") : null;
}
