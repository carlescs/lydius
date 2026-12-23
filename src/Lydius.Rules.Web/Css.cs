using System.Text.RegularExpressions;
using Lydius.Analyzers.Web.Syntax;

namespace Lydius.Rules.Web;

/// <summary>What the CSS rules share: the parts of declarations, selectors and at-rules.</summary>
internal static partial class Css
{
    /// <summary>The property of a declaration, in lower case (custom properties as written); empty when there is none.</summary>
    public static string Property(WebNode declaration)
    {
        var name = declaration.NamedChildren.FirstOrDefault(c => c.Kind == "property_name")?.Text ?? string.Empty;
        return name.StartsWith("--", StringComparison.Ordinal) ? name : name.ToLowerInvariant();
    }

    /// <summary>The value of a declaration, without comments, the semicolon and <c>!important</c>.</summary>
    public static string Value(WebNode declaration)
    {
        var text = declaration.Text;
        var value = Comment().Replace(text[(text.IndexOf(':', StringComparison.Ordinal) + 1)..], " ").Trim().TrimEnd(';');
        return Important().Replace(value, string.Empty).Trim();
    }

    public static bool IsImportant(WebNode declaration) => declaration.NamedChildren.Any(c => c.Kind == "important");

    /// <summary>Whether part of a value is only known later: variables, and what preprocessors and templates fill in.</summary>
    public static bool IsDynamic(string value) => Dynamic().IsMatch(value);

    /// <summary>The declarations directly in a block (or in the block of a rule).</summary>
    public static List<WebNode> Declarations(WebNode? node)
    {
        var block = node?.Kind == "block" ? node : node?.NamedChildren.FirstOrDefault(c => c.Kind == "block");
        return block?.NamedChildren.Where(c => c.Kind == "declaration" && Property(c).Length > 0).ToList() ?? [];
    }

    /// <summary>The rule or at-rule whose block a declaration is in.</summary>
    public static WebNode? Owner(WebNode declaration) => declaration.Parent is { Kind: "block" } block ? block.Parent : null;

    /// <summary>The name of an at-rule in lower case, without the at sign; empty for other nodes.</summary>
    public static string AtRule(WebNode? node)
    {
        if (node is null)
        {
            return string.Empty;
        }

        return AtName().Match(node.Text) is { Success: true } match ? match.Groups[1].Value.ToLowerInvariant() : string.Empty;
    }

    /// <summary>What an at-rule has between its name and its block or semicolon.</summary>
    public static string Prelude(WebNode node)
    {
        var text = Comment().Replace(node.Text, " ");
        var start = AtName().Match(text).Length;
        var end = text.IndexOf('{', start);
        return Spaces().Replace((end < 0 ? text[start..].TrimEnd(';') : text[start..end]).Trim(), " ");
    }

    /// <summary>The selectors of a rule, whitespace collapsed; empty for other nodes.</summary>
    public static string Selectors(WebNode? rule) =>
        rule?.NamedChildren.FirstOrDefault(c => c.Kind == "selectors") is { } selectors ? Spaces().Replace(Comment().Replace(selectors.Text, " ").Trim(), " ") : string.Empty;

    /// <summary>The parts of a value between commas that are not inside parentheses or quotes.</summary>
    public static List<string> List(string value)
    {
        List<string> parts = [];
        var depth = 0;
        var start = 0;
        var quote = '\0';
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (quote != '\0')
            {
                quote = c == quote ? '\0' : quote;
            }
            else if (c is '"' or '\'')
            {
                quote = c;
            }
            else if (c is '(' or ')')
            {
                depth += c == '(' ? 1 : -1;
            }
            else if (c == ',' && depth == 0)
            {
                parts.Add(value[start..i].Trim());
                start = i + 1;
            }
        }

        parts.Add(value[start..].Trim());
        return parts;
    }

    /// <summary>The text with comments, strings and <c>url(…)</c> blanked out, so that places stay the same.</summary>
    public static string Blanked(string text) => Opaque().Replace(text, m => Visible().Replace(m.Value, " "));

    /// <summary>The smallest node that covers a place in the text.</summary>
    public static WebNode NodeAt(WebSyntaxTree tree, int index)
    {
        var node = tree.Root;
        while (node.NamedChildren.FirstOrDefault(c => c.StartIndex <= index && index < c.EndIndex) is { } child)
        {
            node = child;
        }

        return node;
    }

    /// <summary>Whether the file is written for a preprocessor or a template engine rather than for browsers.</summary>
    public static bool IsPlain(WebSyntaxTree tree) => !Preprocessor().IsMatch(tree.Text);

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex Comment();

    [GeneratedRegex(@"!\s*important\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Important();

    [GeneratedRegex(@"\bvar\(|\benv\(|\battr\(|\bif\(|--[\w-]+\(|\btheme\(|\bscreen\(|\$|#\{|\{\{|<%|@|%%", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Dynamic();

    [GeneratedRegex(@"^\s*@([\w-]+)", RegexOptions.CultureInvariant)]
    private static partial Regex AtName();

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
    private static partial Regex Spaces();

    [GeneratedRegex(@"/\*.*?(?:\*/|\z)|""(?:\\.|[^""\\\n])*""|'(?:\\.|[^'\\\n])*'|\burl\([^)""']*\)", RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Opaque();

    [GeneratedRegex(@"[^\r\n]", RegexOptions.CultureInvariant)]
    private static partial Regex Visible();

    [GeneratedRegex(@"^\s*\$[\w-]+\s*:|#\{|\{\{|<%|\{%|^\s*@(?:include|mixin)\b", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex Preprocessor();
}
