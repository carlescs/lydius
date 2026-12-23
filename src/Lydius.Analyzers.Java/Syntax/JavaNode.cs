namespace Lydius.Analyzers.Java.Syntax;

/// <summary>
/// A node of a parsed Java file. Rules see these, never the tree-sitter binding, so the parser can change without
/// breaking plugins. <see cref="Kind"/> and the field names are tree-sitter's (<c>method_invocation</c>,
/// <c>object</c>, <c>arguments</c>…): see the java grammar. A node is valid while its <see cref="JavaSyntaxTree"/> is:
/// the analyzer disposes the tree after the rules ran.
/// </summary>
public sealed class JavaNode : IEquatable<JavaNode>
{
    private readonly TreeSitter.Node node;
    private string? kind;

    internal JavaNode(JavaSyntaxTree tree, TreeSitter.Node node)
    {
        Tree = tree;
        this.node = node;
    }

    public JavaSyntaxTree Tree { get; }

    /// <summary>The grammar's node type, e.g. <c>method_invocation</c>; for anonymous nodes, the token (<c>=</c>, <c>+</c>).</summary>
    public string Kind => kind ??= node.Type;

    public string Text => node.Text;

    /// <summary>False for punctuation and keywords.</summary>
    public bool IsNamed => node.IsNamed;

    /// <summary>A syntax error, or a token the parser had to assume.</summary>
    public bool IsError => node.IsError || node.IsMissing;

    /// <summary>Where the node starts in <see cref="JavaSyntaxTree.Text"/>, to tell adjacent nodes from separated ones.</summary>
    public int StartIndex => node.StartIndex;

    /// <summary>Where the node ends in <see cref="JavaSyntaxTree.Text"/>, exclusive.</summary>
    public int EndIndex => node.EndIndex;

    /// <summary>1-based.</summary>
    public int StartLine => node.StartPosition.Row + 1;

    /// <summary>1-based.</summary>
    public int EndLine => node.EndPosition.Row + 1;

    public JavaNode? Parent => node.Parent is { } parent ? new JavaNode(Tree, parent) : null;

    public IEnumerable<JavaNode> Children => node.Children.Select(Wrap);

    public IEnumerable<JavaNode> NamedChildren => node.NamedChildren.Select(Wrap);

    /// <summary>The child in the grammar's field <paramref name="name"/> (<c>name</c>, <c>object</c>, <c>arguments</c>…).</summary>
    public JavaNode? Field(string name) => node.GetChildForField(name) is { } child ? Wrap(child) : null;

    /// <summary>The children in field <paramref name="name"/>, for fields that repeat.</summary>
    public IEnumerable<JavaNode> Fields(string name) => node.GetChildrenForField(name).Select(Wrap);

    /// <summary>The named nodes below this one, in document order.</summary>
    public IEnumerable<JavaNode> Descendants() =>
        Lydius.Core.Analysis.TreeWalk.Descendants(node, n => n.NamedChildren).Select(Wrap);

    /// <summary>The named nodes of kind <paramref name="kind"/> below this one.</summary>
    public IEnumerable<JavaNode> Descendants(string kind) => Descendants().Where(n => n.Kind == kind);

    /// <summary>The parent, its parent, and so on up to the root.</summary>
    public IEnumerable<JavaNode> Ancestors()
    {
        for (var current = Parent; current is not null; current = current.Parent)
        {
            yield return current;
        }
    }

    public bool Equals(JavaNode? other) => other is not null && node.Equals(other.node);

    public override bool Equals(object? obj) => Equals(obj as JavaNode);

    public override int GetHashCode() => node.GetHashCode();

    public override string ToString() => $"{Kind} ({StartLine}): {Text}";

    private JavaNode Wrap(TreeSitter.Node child) => new(Tree, child);
}
