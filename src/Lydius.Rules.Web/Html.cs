using System.Text.RegularExpressions;
using Lydius.Analyzers.Web.Syntax;

namespace Lydius.Rules.Web;

/// <summary>What the HTML rules share: what kind of element it is, its text, and whether a template fills it in.</summary>
internal static partial class Html
{
    private static readonly HashSet<string> Interactive = new(StringComparer.Ordinal)
    {
        "a", "audio", "button", "details", "embed", "iframe", "input", "label", "object", "option", "select", "summary", "textarea", "video", "area", "dialog",
    };

    /// <summary>Whether users act on the element by itself. Custom elements may do anything, so they count too.</summary>
    public static bool IsInteractive(HtmlElement element) => Interactive.Contains(element.TagName) || !IsStandard(element);

    /// <summary>An element of HTML, not a custom one, a component or a template construct such as <c>&lt;ng-content&gt;</c>.</summary>
    public static bool IsStandard(HtmlElement element) => CssNames.Elements.Contains(element.TagName) && element.TagName != "template" && element.TagName != "slot";

    /// <summary>The role that is written on the element, in lower case; empty when there is none.</summary>
    public static string Role(HtmlElement element) => element.Value("role")?.ToLowerInvariant() ?? string.Empty;

    /// <summary>Whether a value has parts that a template engine fills in.</summary>
    public static bool IsDynamic(string? value) => value is not null && Template().IsMatch(value);

    /// <summary>The element this one is directly inside.</summary>
    public static HtmlElement? Parent(HtmlElement element) => element.Ancestors().FirstOrDefault();

    /// <summary>The elements directly inside this one.</summary>
    public static IEnumerable<HtmlElement> Children(HtmlElement element) => element.Node.NamedChildren.Select(HtmlElement.FromNode).OfType<HtmlElement>();

    /// <summary>The text in the element, whitespace collapsed.</summary>
    public static string Text(HtmlElement element) =>
        Spaces().Replace(string.Join(' ', element.Node.Descendants().Where(n => n.Kind is "text" or "entity").Select(n => n.Text)), " ").Trim();

    /// <summary>Whether the file is a whole page rather than a component or a part for a template engine.</summary>
    public static bool IsPage(WebSyntaxTree tree) => tree.Elements().Any(e => e.TagName == "html");

    /// <summary>Whether a template engine changes the file: parts can be left out or repeated.</summary>
    public static bool IsTemplate(WebSyntaxTree tree) => Template().IsMatch(tree.Text);

    /// <summary>Whether code runs on an event, however it is written: <c>onclick</c>, <c>(click)</c>, <c>@click</c>, <c>v-on:click</c>.</summary>
    public static bool Handles(HtmlElement element, params ReadOnlySpan<string> events)
    {
        foreach (var name in events)
        {
            if (element.Attributes.Any(a => string.Equals(EventOf(a.Name), name, StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The event that an attribute handles, without modifiers (<c>.stop</c>, <c>.enter</c>); null for other attributes.</summary>
    private static string? EventOf(string attribute)
    {
        var name = Handled(attribute);
        var dot = name?.IndexOf('.', StringComparison.Ordinal) ?? -1;
        return dot > 0 ? name![..dot] : name;
    }

    private static string? Handled(string attribute)
    {
        if (attribute.StartsWith("on", StringComparison.OrdinalIgnoreCase) && !attribute.Contains('-', StringComparison.Ordinal))
        {
            return attribute[2..];
        }

        if (attribute is ['(', .., ')'])
        {
            return attribute[1..^1];
        }

        if (attribute.StartsWith('@'))
        {
            return attribute[1..];
        }

        return attribute.StartsWith("v-on:", StringComparison.OrdinalIgnoreCase) ? attribute[5..] : null;
    }

    [GeneratedRegex(@"\{\{|\{%|<%|<\?|\$\{|^\s*@(?:if|for|switch|foreach|model|section|using)\b|\*ng(?:If|For)|\bv-(?:if|for)\b|\bth:|\[%", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex Template();

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
    private static partial Regex Spaces();
}
