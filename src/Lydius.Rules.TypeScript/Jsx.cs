using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;

namespace Lydius.Rules.TypeScript;

/// <summary>JSX elements: <c>jsx_opening_element</c> and <c>jsx_self_closing_element</c> nodes.</summary>
internal static class Jsx
{
    private static readonly HashSet<string> InteractiveTags = new(StringComparer.Ordinal)
    {
        "button", "input", "select", "textarea", "option", "summary", "details", "label", "audio", "video", "iframe", "embed", "menuitem", "dialog",
    };

    /// <summary>The element's name: <c>div</c>, <c>Button</c>, <c>Menu.Item</c>.</summary>
    public static string Tag(TsNode element) => element.Field("name")?.Text ?? string.Empty;

    /// <summary>Whether it is an HTML element rather than a component.</summary>
    public static bool IsHtml(TsNode element) => Tag(element) is [>= 'a' and <= 'z', ..] tag && !tag.Contains('.', StringComparison.Ordinal) && !tag.Contains('-', StringComparison.Ordinal);

    public static TsNode? Attribute(TsNode element, string name) =>
        element.Fields("attribute").FirstOrDefault(a => a.Kind == "jsx_attribute" && a.NamedChildren.FirstOrDefault()?.Text == name);

    /// <summary>Whether it has the attribute, or spreads an object that may hold it.</summary>
    public static bool Has(TsNode element, string name) => HasSpread(element) || Attribute(element, name) is not null;

    public static bool HasSpread(TsNode element) => element.Fields("attribute").Any(a => a.Kind == "jsx_expression")
        || element.NamedChildren.Any(a => a.Kind == "jsx_expression");

    /// <summary>The attribute's value node: a string, or the expression in braces.</summary>
    public static TsNode? ValueNode(TsNode? attribute) => attribute?.NamedChildren.Skip(1).FirstOrDefault() switch
    {
        { Kind: "jsx_expression" } braces => braces.NamedChildren.FirstOrDefault(c => c.Kind != "comment"),
        var value => value,
    };

    /// <summary>The attribute's constant text (or number); null when it is missing or computed.</summary>
    public static string? Value(TsNode element, string name) => ValueNode(Attribute(element, name)) switch
    {
        null => null,
        { Kind: "number" } number => number.Text,
        { Kind: "unary_expression" } negative => negative.Text,
        { Kind: "true" or "false" } boolean => boolean.Text,
        var value => TsSyntaxTree.StringValue(value),
    };

    /// <summary>The children of the element, without blank text; empty when it closes itself.</summary>
    public static List<TsNode> Children(TsNode element) => element is { Kind: "jsx_opening_element", Parent: { Kind: "jsx_element" } whole }
        ? [.. whole.NamedChildren.Where(c => !c.Equals(element) && c.Kind != "jsx_closing_element"
            && (c.Kind != "jsx_text" || c.Text.Trim().Length > 0)
            && (c.Kind != "jsx_expression" || c.NamedChildren.Any(e => e.Kind != "comment")))]
        : [];

    /// <summary>The elements inside this one, at any depth.</summary>
    public static IEnumerable<TsNode> Inside(TsNode element) => element is { Kind: "jsx_opening_element", Parent: { Kind: "jsx_element" } whole }
        ? whole.Descendants().Where(n => n.Kind is "jsx_opening_element" or "jsx_self_closing_element" && !n.Equals(element))
        : [];

    /// <summary>The elements around this one, the nearest first.</summary>
    public static IEnumerable<TsNode> Around(TsNode element) => element.Ancestors().Where(a => a.Kind == "jsx_element")
        .Select(a => a.Field("open_tag")).OfType<TsNode>().Where(a => !a.Equals(element));

    /// <summary>Whether users can focus and use the element without more ado.</summary>
    public static bool IsInteractive(TsNode element) => InteractiveTags.Contains(Tag(element)) || Tag(element) is "a" or "area" && Has(element, "href");

    public static bool IsInteractiveRole(string role) => Aria.IsInteractiveRole(role);

    /// <summary>Whether screen readers skip the element.</summary>
    public static bool IsHidden(TsNode element) => Attribute(element, "aria-hidden") is { } hidden && ValueNode(hidden)?.Text is not ("false" or "\"false\"")
        || Value(element, "role") is "presentation" or "none" || Value(element, "type") == "hidden";

    /// <summary>Whether it has text, or children that may give it some.</summary>
    public static bool HasContent(TsNode element) => HasSpread(element) || Attribute(element, "children") is not null || Attribute(element, "dangerouslySetInnerHTML") is not null
        || Attribute(element, "aria-label") is not null || Attribute(element, "aria-labelledby") is not null || Attribute(element, "title") is not null
        || Children(element).Exists(c => c.Kind is not ("jsx_element" or "jsx_self_closing_element")
            || (c.Field("open_tag") ?? c) is { } child && Attribute(child, "aria-hidden") is null
                && (!IsHtml(child) || Tag(child) is "img" or "svg" or "object" || HasContent(child)));

    /// <summary>The names of the event handlers it has.</summary>
    public static bool Handles(TsNode element, params string[] events) => Array.Exists(events, e => Attribute(element, e) is not null);
}
