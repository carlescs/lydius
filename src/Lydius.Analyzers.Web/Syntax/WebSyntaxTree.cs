namespace Lydius.Analyzers.Web.Syntax;

/// <summary>The grammar a file is parsed with, chosen by its extension.</summary>
public enum WebLanguage
{
    /// <summary><c>.html</c> and <c>.htm</c> files, Angular and other templates included.</summary>
    Html,

    /// <summary><c>.css</c> files, and the CSS of HTML <c>&lt;style&gt;</c> elements.</summary>
    Css,
}

/// <summary>One parsed HTML or CSS file, or the CSS of one <c>&lt;style&gt;</c> element (tree-sitter: syntax only).</summary>
public sealed class WebSyntaxTree : IDisposable
{
    private readonly TreeSitter.Language language;
    private readonly TreeSitter.Parser parser;
    private readonly TreeSitter.Tree tree;
    private Dictionary<string, List<WebNode>>? nodesByKind;
    private List<HtmlElement>? elements;

    private WebSyntaxTree(WebLanguage kind, string text, int lineOffset)
    {
        Language = kind;
        Text = text;
        LineOffset = lineOffset;
        language = new TreeSitter.Language(kind == WebLanguage.Html ? "HTML" : "CSS");
        parser = new TreeSitter.Parser(language);
        tree = parser.Parse(text) ?? throw new InvalidOperationException("tree-sitter returned no tree.");
        Root = new WebNode(this, tree.RootNode);
    }

    public WebLanguage Language { get; }

    public string Text { get; }

    public WebNode Root { get; }

    /// <summary>Lines before <see cref="Text"/> in its file: non-zero for the CSS of a <c>&lt;style&gt;</c> element.</summary>
    public int LineOffset { get; }

    /// <param name="lineOffset">Lines of the file before <paramref name="text"/>, for CSS taken out of an HTML file.</param>
    public static WebSyntaxTree Parse(string text, WebLanguage language, int lineOffset = 0) => new(language, text, lineOffset);

    /// <summary>The language for a file name, or null when it is not HTML or CSS.</summary>
    public static WebLanguage? LanguageFor(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".html" or ".htm" => WebLanguage.Html,
        ".css" => WebLanguage.Css,
        _ => null,
    };

    /// <summary>Every HTML element of the document, <c>&lt;script&gt;</c> and <c>&lt;style&gt;</c> included, in document order.</summary>
    public IEnumerable<HtmlElement> Elements() => elements ??= Language == WebLanguage.Html
        ? [.. Root.Descendants().Where(n => n.Kind is "element" or "script_element" or "style_element").Select(HtmlElement.Create).OfType<HtmlElement>()]
        : [];

    /// <summary>
    /// The named nodes of the given kinds, in document order within each kind. The tree is walked once, however many
    /// rules ask (ADR 0079).
    /// </summary>
    public IEnumerable<WebNode> Nodes(params IReadOnlyList<string> kinds)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        if (nodesByKind is null)
        {
            nodesByKind = new Dictionary<string, List<WebNode>>(StringComparer.Ordinal) { [Root.Kind] = [Root] };
            foreach (var node in Root.Descendants())
            {
                if (!nodesByKind.TryGetValue(node.Kind, out var sameKind))
                {
                    nodesByKind[node.Kind] = sameKind = [];
                }

                sameKind.Add(node);
            }
        }

        return kinds.SelectMany(kind => nodesByKind.GetValueOrDefault(kind) ?? []);
    }

    public void Dispose()
    {
        tree.Dispose();
        parser.Dispose();
        language.Dispose();
    }
}
