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

    internal WebNode(WebSyntaxTree tree, TreeSitter.Node node)
    {
        Tree = tree;
        this.node = node;
    }

    public WebSyntaxTree Tree { get; }

    /// <summary>The grammar's node type, e.g. <c>element</c>; for anonymous nodes, the token (<c>{</c>, <c>;</c>).</summary>
    public string Kind => node.Type;

    public string Text => node.Text;

    /// <summary>False for punctuation.</summary>
    public bool IsNamed => node.IsNamed;

    /// <summary>A syntax error, or a token the parser had to assume.</summary>
    public bool IsError => node.IsError || node.IsMissing;

    /// <summary>1-based, in the file: CSS in an HTML <c>&lt;style&gt;</c> element counts from the file's first line.</summary>
    public int StartLine => node.StartPosition.Row + 1 + Tree.LineOffset;

    /// <summary>1-based, in the file.</summary>
    public int EndLine => node.EndPosition.Row + 1 + Tree.LineOffset;

    public WebNode? Parent => node.Parent is { } parent ? new WebNode(Tree, parent) : null;

    public IEnumerable<WebNode> Children => node.Children.Select(Wrap);

    public IEnumerable<WebNode> NamedChildren => node.NamedChildren.Select(Wrap);

    /// <summary>The named nodes below this one, in document order.</summary>
    public IEnumerable<WebNode> Descendants()
    {
        var pending = new Stack<TreeSitter.Node>();
        for (var i = node.NamedChildren.Count - 1; i >= 0; i--)
        {
            pending.Push(node.NamedChildren[i]);
        }

        while (pending.TryPop(out var current))
        {
            yield return Wrap(current);
            var children = current.NamedChildren;
            for (var i = children.Count - 1; i >= 0; i--)
            {
                pending.Push(children[i]);
            }
        }
    }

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

    private WebNode Wrap(TreeSitter.Node child) => new(Tree, child);
}
