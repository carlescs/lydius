using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Pages whose <c>&lt;head&gt;</c> has no <c>&lt;link rel="icon"&gt;</c>: browsers ask for <c>/favicon.ico</c> each
/// time.
/// </summary>
[LydiusRule(
    "html/missing-favicon",
    FindingKind.Sast,
    "Page without an icon",
    Severity.Info,
    "Pages whose <head> has no <link rel=\"icon\">: browsers ask for /favicon.ico each time.",
    HelpUri = "https://developer.mozilla.org/en-US/docs/Glossary/Favicon",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class MissingFaviconRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.TagName == "head" && !element.Descendants().Any(e => e.TagName == "link" && e.Value("rel")?.Contains("icon", StringComparison.OrdinalIgnoreCase) == true) && !Html.IsTemplate(element.Node.Tree) ? At(element.Tag, "Browsers ask for /favicon.ico each time. Add <link rel=\"icon\">.") : null;
}
