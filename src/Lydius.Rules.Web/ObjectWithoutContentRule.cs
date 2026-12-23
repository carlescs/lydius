using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>&lt;object&gt;</c> with nothing in it for browsers that cannot show it.
/// </summary>
[LydiusRule(
    "html/object-without-content",
    FindingKind.Sast,
    "Object without other content",
    Severity.Low,
    "<object> with nothing in it for browsers that cannot show it.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-5264",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class ObjectWithoutContentRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.TagName == "object" && !Accessibility.IsHidden(element) && !Accessibility.HasNamingAttribute(element) && !Accessibility.HasContentName(element) && !Html.Children(element).Any(e => e.TagName != "param") ? At(element.Tag, "Browsers that cannot show this show nothing. Put a text or a link in it.") : null;
}
