using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>tabindex="0"</c> on an element without a role or an event (scrollable regions have <c>role="region"</c>).
/// </summary>
[LydiusRule(
    "html/tabindex-on-static-element",
    FindingKind.Sast,
    "Keyboard stop on an element that does nothing",
    Severity.Low,
    "tabindex=\"0\" on an element without a role or an event (scrollable regions have role=\"region\").",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-6845",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class TabindexOnStaticElementRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.Value("tabindex") == "0" && Html.IsStandard(element) && !Html.IsInteractive(element) && !element.Has("role") && !element.Has("contenteditable") && !element.Attributes.Any(a => a.Name.StartsWith("on", StringComparison.OrdinalIgnoreCase) || a.Name is ['(', ..] or ['@', ..] or ['#', ..] or ['*', ..] || a.Name.StartsWith("v-on", StringComparison.Ordinal) || a.Name.StartsWith("data-", StringComparison.Ordinal) || a.Name.Contains("cdk", StringComparison.OrdinalIgnoreCase)) && !element.Has("aria-label") && !element.Has("aria-labelledby") ? At(element.Attribute("tabindex")!.Node, "Keyboard users stop here for nothing. Remove it, or add the role it has.") : null;
}
