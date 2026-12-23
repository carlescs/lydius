using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>style="…"</c>: it cannot be shared, and a content security policy blocks it.
/// </summary>
[LydiusRule(
    "html/inline-style",
    FindingKind.Sast,
    "Style in an attribute",
    Severity.Info,
    "style=\"…\": it cannot be shared, and a content security policy blocks it.",
    HelpUri = "https://developer.mozilla.org/en-US/docs/Web/HTML/Global_attributes/style",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class InlineStyleRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.Attribute("style") is { Value.Length: > 0 } style ? At(style.Node, "Use a class.") : null;
}
