namespace Lydius.Analyzers.Web.Syntax;

/// <summary>
/// A node of a parsed HTML or CSS file. Rules see these, never the tree-sitter binding, so the parser can change without
/// breaking plugins. <see cref="Kind"/> is the grammar's node type (<c>element</c>, <c>start_tag</c>, <c>attribute</c>;
/// <c>rule_set</c>, <c>declaration</c>, <c>property_name</c>…): see the html and css grammars. A node is valid while its
/// <see cref="WebSyntaxTree"/> is: the analyzer disposes the tree after the rules ran.
/// </summary>
public sealed class WebNode : IEquatable<WebNode>
{
    private readonly TreeSitter.Node node;
    private string? kind;
    private WebNode? parent;
    private WebNode[]? namedChildren;

    /// <param name="parent">The node this one was reached from: tree-sitter itself looks for a parent from the root down.</param>
    internal WebNode(WebSyntaxTree tree, TreeSitter.Node node, WebNode? parent = null)
    {
        Tree = tree;
        this.node = node;
        this.parent = parent;
    }

    public WebSyntaxTree Tree { get; }

    /// <summary>The grammar's node type, e.g. <c>element</c>; for anonymous nodes, the token (<c>{</c>, <c>;</c>).</summary>
    public string Kind => kind ??= node.Type;

    public string Text => node.Text;

    /// <summary>False for punctuation.</summary>
    public bool IsNamed => node.IsNamed;

    /// <summary>A syntax error, or a token the parser had to assume.</summary>
    public bool IsError => node.IsError || node.IsMissing;

    /// <summary>Where the node starts in <see cref="WebSyntaxTree.Text"/>, to tell adjacent nodes from separated ones.</summary>
    public int StartIndex => node.StartIndex;

    /// <summary>Where the node ends in <see cref="WebSyntaxTree.Text"/>, exclusive.</summary>
    public int EndIndex => node.EndIndex;

    /// <summary>1-based, in the file: CSS in an HTML <c>&lt;style&gt;</c> element counts from the file's first line.</summary>
    public int StartLine => node.StartPosition.Row + 1 + Tree.LineOffset;

    /// <summary>1-based, in the file.</summary>
    public int EndLine => node.EndPosition.Row + 1 + Tree.LineOffset;

    public WebNode? Parent => parent ??= node.Parent is { } found ? new WebNode(Tree, found) : null;

    public IEnumerable<WebNode> Children => node.Children.Select(Wrap);

    public IEnumerable<WebNode> NamedChildren => CachedChildren;

    /// <summary>Kept, as many rules ask for the children of the same nodes.</summary>
    private WebNode[] CachedChildren => namedChildren ??= [.. node.NamedChildren.Select(Wrap)];

    /// <summary>The named nodes below this one, in document order.</summary>
    public IEnumerable<WebNode> Descendants() =>
        Lydius.Core.Analysis.TreeWalk.Descendants(this, n => n.CachedChildren);

    /// <summary>The named nodes of kind <paramref name="kind"/> below this one.</summary>
    public IEnumerable<WebNode> Descendants(string kind) => Descendants().Where(n => n.Kind == kind);

    /// <summary>The parent, its parent, and so on up to the root.</summary>
    public IEnumerable<WebNode> Ancestors()
    {
        for (var current = Parent; current is not null; current = current.Parent)
        {
            yield return current;
        }
    }

    public bool Equals(WebNode? other) => other is not null && node.Equals(other.node);

    public override bool Equals(object? obj) => Equals(obj as WebNode);

    public override int GetHashCode() => node.GetHashCode();

    public override string ToString() => $"{Kind} ({StartLine}): {Text}";

    private WebNode Wrap(TreeSitter.Node child) => new(Tree, child, this);
}
