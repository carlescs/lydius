using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>&lt;div role="button"&gt;</c>, where <c>&lt;button&gt;</c> also works with the keyboard.
/// </summary>
[LydiusRule(
    "html/prefer-native-element",
    FindingKind.Sast,
    "Role instead of the element that has it",
    Severity.Info,
    "<div role=\"button\">, where <button> also works with the keyboard.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-6819",
    Group = "Accessibility",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class PreferNativeElementRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element) =>
        Html.Role(element) is { Length: > 0 } role && element.TagName is "div" or "span" && Aria.NativeElement(role) is { } native ? At(element.Attribute("role")!.Node, $"Use <{native}>, which does all of it by itself.") : null;
}
