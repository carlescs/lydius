namespace Lydius.Analyzers.Web.Syntax;

/// <summary>An attribute as written: <c>href="/a"</c> is (<c>href</c>, <c>/a</c>); <c>disabled</c> has no value.</summary>
/// <param name="Name">As written, so <c>[src]</c> and <c>(click)</c> keep their brackets.</param>
/// <param name="Value">Without quotes; null for an attribute without a value.</param>
/// <param name="Node">The whole <c>attribute</c> node.</param>
public sealed record HtmlAttr(string Name, string? Value, WebNode Node);

/// <summary>
/// An HTML element with its tag name and attributes, read from its start tag (or self-closing tag). Template bindings
/// (Angular's <c>[src]</c>, <c>[attr.src]</c> and <c>bind-src</c>, Vue's <c>:src</c> and <c>v-bind:src</c>) are kept
/// as written; <see cref="IsBound"/> tells whether one sets an attribute at run time.
/// </summary>
public sealed class HtmlElement
{
    private HtmlElement(WebNode node, WebNode tag, string tagName, IReadOnlyList<HtmlAttr> attributes)
    {
        Node = node;
        Tag = tag;
        TagName = tagName;
        Attributes = attributes;
    }

    /// <summary>The whole element (<c>element</c>, <c>script_element</c> or <c>style_element</c>).</summary>
    public WebNode Node { get; }

    /// <summary>The start tag, or the self-closing tag: findings point here, not at the element's content.</summary>
    public WebNode Tag { get; }

    /// <summary>Lower case.</summary>
    public string TagName { get; }

    public IReadOnlyList<HtmlAttr> Attributes { get; }

    /// <summary>The first attribute named <paramref name="name"/>, ignoring case; bindings are not attributes here.</summary>
    public HtmlAttr? Attribute(string name) =>
        Attributes.FirstOrDefault(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>The value of <paramref name="name"/>, trimmed; null when it is missing or has no value.</summary>
    public string? Value(string name) => Attribute(name)?.Value?.Trim();

    /// <summary>Whether a template binding sets <paramref name="name"/>: its value is only known at run time.</summary>
    public bool IsBound(string name) => Attributes.Any(a => BoundName(a.Name) is { } bound && string.Equals(bound, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>Whether <paramref name="name"/> is written or bound.</summary>
    public bool Has(string name) => Attribute(name) is not null || IsBound(name);

    /// <summary>The elements this one is inside, innermost first.</summary>
    public IEnumerable<HtmlElement> Ancestors() =>
        Node.Ancestors().Where(n => n.Kind is "element").Select(Create).OfType<HtmlElement>();

    /// <summary>The elements inside this one, in document order.</summary>
    public IEnumerable<HtmlElement> Descendants() =>
        Node.Descendants().Where(n => n.Kind is "element").Select(Create).OfType<HtmlElement>();

    /// <summary>The element an <c>element</c> node is, or null for other nodes (text, comments) and broken tags.</summary>
    public static HtmlElement? FromNode(WebNode node) => node.Kind is "element" or "script_element" or "style_element" ? Create(node) : null;

    internal static HtmlElement? Create(WebNode node)
    {
        var tag = node.NamedChildren.FirstOrDefault(c => c.Kind is "start_tag" or "self_closing_tag");
        var name = tag?.NamedChildren.FirstOrDefault(c => c.Kind == "tag_name")?.Text;
        if (tag is null || name is null)
        {
            return null;
        }

        var attributes = tag.NamedChildren.Where(c => c.Kind == "attribute").Select(ReadAttribute).OfType<HtmlAttr>().ToList();
        return new HtmlElement(node, tag, name.ToLowerInvariant(), attributes);
    }

    private static HtmlAttr? ReadAttribute(WebNode attribute)
    {
        var parts = attribute.NamedChildren.ToList();
        var name = parts.FirstOrDefault(p => p.Kind == "attribute_name")?.Text;
        if (name is null)
        {
            return null;
        }

        var value = parts.FirstOrDefault(p => p.Kind is "attribute_value" or "quoted_attribute_value") switch
        {
            null => null,
            { Kind: "attribute_value" } plain => plain.Text,
            var quoted => quoted.NamedChildren.FirstOrDefault(c => c.Kind == "attribute_value")?.Text ?? string.Empty,
        };
        return new HtmlAttr(name, value, attribute);
    }

    /// <summary>The attribute a binding sets: <c>src</c> for <c>[src]</c>, <c>[attr.src]</c>, <c>bind-src</c>, <c>:src</c> and <c>v-bind:src</c>.</summary>
    private static string? BoundName(string name)
    {
        if (name.Length > 2 && name[0] == '[' && name[^1] == ']')
        {
            var inner = name[1..^1];
            return inner.StartsWith("attr.", StringComparison.OrdinalIgnoreCase) ? inner[5..] : inner;
        }

        if (name.StartsWith("bind-", StringComparison.OrdinalIgnoreCase))
        {
            return name[5..];
        }

        if (name.StartsWith("v-bind:", StringComparison.OrdinalIgnoreCase))
        {
            return name[7..];
        }

        return name.Length > 1 && name[0] == ':' ? name[1..] : null;
    }

    public override string ToString() => $"<{TagName}> ({Tag.StartLine})";
}
