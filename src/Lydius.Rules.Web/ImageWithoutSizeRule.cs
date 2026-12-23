using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>&lt;img&gt;</c> without <c>width</c> and <c>height</c>: the page jumps when it loads.
/// </summary>
[LydiusRule(
    "html/image-without-size",
    FindingKind.Sast,
    "Image without a size",
    Severity.Info,
    "<img> without width and height: the page jumps when it loads.",
    HelpUri = "https://web.dev/articles/optimize-cls",
    Group = "Performance",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ImageWithoutSizeRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.TagName == "img" && !(element.Has("width") && element.Has("height")) && !element.Has("style") && !element.IsBound("ngSrc") && element.Attribute("ngSrc") is null ? At(element.Tag, "The page jumps when it loads. Add width and height.") : null;
}
