using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>aria-checked</c> on a link, and roles and ARIA attributes on <c>&lt;meta&gt;</c>, <c>&lt;script&gt;</c>,
/// <c>&lt;style&gt;</c> and other elements that are never shown.
/// </summary>
[LydiusRule(
    "html/unsupported-aria-property",
    FindingKind.Sast,
    "ARIA attribute that the element does not support",
    Severity.Low,
    "aria-checked on a link, and roles and ARIA attributes on <meta>, <script>, <style> and other elements that are never shown.",
    HelpUri = "https://rules.sonarsource.com/web/RSPEC-6811",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class UnsupportedAriaPropertyRule : HtmlElementRule
{
    protected override WebRuleMatch? Check(HtmlElement element)
    {
        if (element.TagName is "meta" or "script" or "style" or "head" or "title" or "base" or "source" or "track" or "param" or "col" && element.Attributes.FirstOrDefault(a => a.Name.StartsWith("aria-", StringComparison.OrdinalIgnoreCase) && !a.Name.Equals("aria-hidden", StringComparison.OrdinalIgnoreCase) || a.Name.Equals("role", StringComparison.OrdinalIgnoreCase)) is { } useless)
        {
            return At(useless.Node, $"<{element.TagName}> is never shown, so this does nothing.");
        }

        if (RoleOf(element) is { } role && !element.IsBound("role") && Aria.IsRole(role) && element.Attributes.FirstOrDefault(a => a.Name.StartsWith("aria-", StringComparison.OrdinalIgnoreCase) && !Aria.Supports(role, a.Name)) is { } attribute)
        {
            return At(attribute.Node, $"The role {role} does not support {attribute.Name}, so screen readers ignore it.");
        }

        return null;
    }

    private static string? RoleOf(HtmlElement element)
    {
        if (Html.Role(element) is { Length: > 0 } written)
        {
            return written;
        }

        return element.TagName == "a" && element.Has("href") ? "link" : Aria.ImplicitRole(element.TagName);
    }
}
