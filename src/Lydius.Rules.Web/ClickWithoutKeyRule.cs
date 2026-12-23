using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>onclick</c>, <c>(click)</c> or <c>@click</c> on a <c>&lt;div&gt;</c> or <c>&lt;span&gt;</c> without a role and
/// <c>tabindex</c> (WCAG 2.1.1). Clicks that only stop the event are left out.
/// </summary>
[LydiusRule(
    "html/click-without-key",
    FindingKind.Sast,
    "Click on an element that the keyboard cannot reach",
    Severity.Low,
    "onclick, (click) or @click on a <div> or <span> without a role and tabindex (WCAG 2.1.1). Clicks that only stop the event are left out.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-6847",
    Group = "Accessibility")]
public sealed class ClickWithoutKeyRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.TagName is "div" or "span" or "li" or "td" or "tr" or "img" or "p" or "section" or "article" or "h1" or "h2" or "h3" or "h4" or "h5" or "h6" or "i" && Html.Handles(element, "click") && !element.Has("role") && !element.Has("tabindex") && !Html.Handles(element, "keydown", "keyup", "keypress", "keydown.enter") && !Accessibility.IsHidden(element) && !element.Has("contenteditable") && !element.Attributes.Any(a => a.Value?.Contains("stopPropagation", StringComparison.Ordinal) == true || a.Name.Contains("click.stop", StringComparison.Ordinal) || a.Name.StartsWith("cdk", StringComparison.OrdinalIgnoreCase))
            && !element.Descendants().Any(e => e.TagName is "a" or "button" or "input") ? At(element.Tag, "Keyboard users cannot do this. Use a <button>.") : null;
}
