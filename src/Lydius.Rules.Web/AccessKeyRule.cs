using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>accesskey</c>: it gets in the way of the shortcuts of browsers and screen readers.
/// </summary>
[LydiusRule(
    "html/access-key",
    FindingKind.Sast,
    "Keyboard shortcut of the page's own",
    Severity.Info,
    "accesskey: it gets in the way of the shortcuts of browsers and screen readers.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-6846",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class AccessKeyRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.Attribute("accesskey") is { } attribute ? At(attribute.Node, "It gets in the way of the shortcuts of browsers and screen readers. Remove it.") : null;
}
