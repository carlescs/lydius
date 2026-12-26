namespace Lydius.Analyzers.Go.Syntax;

/// <summary>
/// A node of a parsed Go file. Rules see these, never the tree-sitter binding, so the parser can change without
/// breaking plugins. <see cref="Kind"/> and the field names are tree-sitter's (<c>call_expression</c>,
/// <c>function</c>, <c>arguments</c>…): see the go grammar. A node is valid while its <see cref="GoSyntaxTree"/> is:
/// the analyzer disposes the tree after the rules ran.
/// </summary>
public sealed class GoNode : IEquatable<GoNode>
{
    private readonly TreeSitter.Node node;
    private string? kind;

    internal GoNode(GoSyntaxTree tree, TreeSitter.Node node)
    {
        Tree = tree;
        this.node = node;
    }

    public GoSyntaxTree Tree { get; }

    /// <summary>The grammar's node type, e.g. <c>call_expression</c>; for anonymous nodes, the token (<c>=</c>, <c>+</c>).</summary>
    public string Kind => kind ??= node.Type;

    public string Text => node.Text;

    /// <summary>False for punctuation and keywords.</summary>
    public bool IsNamed => node.IsNamed;

    /// <summary>A syntax error, or a token the parser had to assume.</summary>
    public bool IsError => node.IsError || node.IsMissing;

    /// <summary>Where the node starts in <see cref="GoSyntaxTree.Text"/>, to tell adjacent nodes from separated ones.</summary>
    public int StartIndex => node.StartIndex;

    /// <summary>Where the node ends in <see cref="GoSyntaxTree.Text"/>, exclusive.</summary>
    public int EndIndex => node.EndIndex;

    /// <summary>1-based.</summary>
    public int StartLine => node.StartPosition.Row + 1;

    /// <summary>1-based.</summary>
    public int EndLine => node.EndPosition.Row + 1;

    public GoNode? Parent => node.Parent is { } parent ? new GoNode(Tree, parent) : null;

    public IEnumerable<GoNode> Children => node.Children.Select(Wrap);

    public IEnumerable<GoNode> NamedChildren => node.NamedChildren.Select(Wrap);

    /// <summary>The child in the grammar's field <paramref name="name"/> (<c>name</c>, <c>operand</c>, <c>arguments</c>…).</summary>
    public GoNode? Field(string name) => node.GetChildForField(name) is { } child ? Wrap(child) : null;

    /// <summary>The children in field <paramref name="name"/>, for fields that repeat.</summary>
    public IEnumerable<GoNode> Fields(string name) => node.GetChildrenForField(name).Select(Wrap);

    /// <summary>The named nodes below this one, in document order.</summary>
    public IEnumerable<GoNode> Descendants() =>
        Lydius.Core.Analysis.TreeWalk.Descendants(node, n => n.NamedChildren).Select(Wrap);

    /// <summary>The named nodes of kind <paramref name="kind"/> below this one.</summary>
    public IEnumerable<GoNode> Descendants(string kind) => Descendants().Where(n => n.Kind == kind);

    /// <summary>The parent, its parent, and so on up to the root.</summary>
    public IEnumerable<GoNode> Ancestors()
    {
        for (var current = Parent; current is not null; current = current.Parent)
        {
            yield return current;
        }
    }

    public bool Equals(GoNode? other) => other is not null && node.Equals(other.node);

    public override bool Equals(object? obj) => Equals(obj as GoNode);

    public override int GetHashCode() => node.GetHashCode();

    public override string ToString() => $"{Kind} ({StartLine}): {Text}";

    private GoNode Wrap(TreeSitter.Node child) => new(Tree, child);
}
