using System.Globalization;
using Lydius.Analyzers.Web.Syntax;

namespace Lydius.Rules.Web;

/// <summary>What the accessibility rules share: names, hidden elements and keyboard focus.</summary>
internal static class Accessibility
{
    /// <summary>Whether <paramref name="name"/> is bound, or written and not blank.</summary>
    public static bool HasValue(HtmlElement element, string name) =>
        element.IsBound(name) || !string.IsNullOrWhiteSpace(element.Value(name));

    /// <summary>Whether the element names itself: <c>aria-label</c>, <c>aria-labelledby</c> or <c>title</c>.</summary>
    public static bool HasNamingAttribute(HtmlElement element) =>
        HasValue(element, "aria-label") || HasValue(element, "aria-labelledby") || HasValue(element, "title");

    /// <summary>Hidden from assistive technology: <c>hidden</c>, <c>aria-hidden="true"</c>, or <c>role="presentation"</c>/<c>"none"</c>.</summary>
    public static bool IsHidden(HtmlElement element) =>
        element.Has("hidden") || IsAriaHidden(element) || element.Value("role")?.ToLowerInvariant() is "presentation" or "none";

    /// <summary><c>aria-hidden="true"</c>, written.</summary>
    public static bool IsAriaHidden(HtmlElement element) =>
        string.Equals(element.Value("aria-hidden"), "true", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Whether the element's content gives it a name: text (template interpolations included), an image with a non-blank
    /// alt, an <c>&lt;svg&gt;</c> with a title, a child with its own <c>aria-label</c>, or anything filled in at run
    /// time (<c>[innerHTML]</c>, <c>v-text</c>, custom elements, <c>&lt;ng-content&gt;</c>, <c>&lt;slot&gt;</c>).
    /// Children hidden with <c>aria-hidden="true"</c> do not count.
    /// </summary>
    public static bool HasContentName(HtmlElement element) => FilledAtRunTime(element) || ContentNames(element.Node);

    private static bool ContentNames(WebNode node)
    {
        foreach (var child in node.NamedChildren)
        {
            switch (child.Kind)
            {
                case "text" or "entity" when !string.IsNullOrWhiteSpace(child.Text):
                    return true;
                case "element" when HtmlElement.FromNode(child) is { } element && Names(element):
                    return true;
            }
        }

        return false;
    }

    private static bool Names(HtmlElement element)
    {
        if (IsAriaHidden(element))
        {
            return false;
        }

        if (element.TagName.Contains('-', StringComparison.Ordinal) || element.TagName is "slot" or "template"
            || FilledAtRunTime(element) || HasValue(element, "aria-label") || HasValue(element, "aria-labelledby"))
        {
            return true;
        }

        return element.TagName switch
        {
            "img" or "area" => HasValue(element, "alt"),
            "input" => string.Equals(element.Value("type"), "image", StringComparison.OrdinalIgnoreCase) && HasValue(element, "alt"),
            "svg" => HasValue(element, "title") || element.Descendants().Any(e => e.TagName == "title" && ContentNames(e.Node)),
            _ => ContentNames(element.Node),
        };
    }

    private static bool FilledAtRunTime(HtmlElement element) =>
        element.IsBound("innerHTML") || element.IsBound("textContent") || element.IsBound("innerText")
        || element.Has("v-html") || element.Has("v-text");

    /// <summary>
    /// Whether the element can take keyboard focus as written: links and areas with an <c>href</c>, buttons and form
    /// fields that are not disabled, frames, <c>contenteditable</c>, and a written <c>tabindex</c> of 0 or more. A
    /// negative or bound <c>tabindex</c> is read as not focusable.
    /// </summary>
    public static bool IsFocusable(HtmlElement element)
    {
        if (element.IsBound("tabindex"))
        {
            return false;
        }

        if (element.Value("tabindex") is { } tabindex)
        {
            return int.TryParse(tabindex, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var index) && index >= 0;
        }

        return element.Value("contenteditable")?.ToLowerInvariant() is "" or "true" or "plaintext-only" || IsNativelyFocusable(element);
    }

    /// <summary>Links and areas with an <c>href</c>, buttons and fields that are not disabled, frames and <c>&lt;summary&gt;</c>.</summary>
    private static bool IsNativelyFocusable(HtmlElement element) => element.TagName switch
    {
        "a" or "area" => element.Has("href"),
        "button" or "select" or "textarea" => !element.Has("disabled"),
        "input" => !element.Has("disabled") && !element.IsBound("type")
            && !string.Equals(element.Value("type"), "hidden", StringComparison.OrdinalIgnoreCase),
        "iframe" or "summary" => true,
        _ => false,
    };
}
