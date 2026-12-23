using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>&lt;form action&gt;</c> without <c>method</c>, or with one that HTML does not have: it is sent with GET, so its
/// fields end up in the address.
/// </summary>
[LydiusRule(
    "html/form-method",
    FindingKind.Sast,
    "Form without a method",
    Severity.Info,
    "<form action> without method, or with one that HTML does not have: it is sent with GET, so its fields end up in the address.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-8699",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class FormMethodRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        element.TagName == "form" && !element.IsBound("method") && element.Has("action") && (element.Value("method") is not { } method || method.ToLowerInvariant() is not ("get" or "post" or "dialog") && !Html.IsDynamic(method)) ? At(element.Tag, "Its fields end up in the address. Say method=\"post\", or method=\"get\" if you mean it.") : null;
}
