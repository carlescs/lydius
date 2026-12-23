using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;

namespace Lydius.Analyzers.CSharp.Rules;

/// <summary>
/// A rule that looks at one node at a time. A file's nodes are listed once and shared by every rule, so more rules do
/// not mean more walks of the tree (ADR 0079).
/// </summary>
/// <typeparam name="TNode">The syntax the rule looks at, or a base type of several.</typeparam>
public abstract class CSharpNodeRule<TNode> : ICSharpRule
    where TNode : SyntaxNode
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(model);
        foreach (var node in SyntaxNodes.Of<TNode>(root))
        {
            ct.ThrowIfCancellationRequested();
            if (Check(node, model, ct) is { } match)
            {
                yield return match;
            }
        }
    }

    /// <summary>The problem at <paramref name="node"/>, or null when there is none.</summary>
    protected abstract RuleMatch? Check(TNode node, SemanticModel model, CancellationToken ct);

    protected static RuleMatch At(SyntaxNode node, string message) => new(node, message);

    /// <summary>A problem shown at a token, such as a member's name, instead of the whole <paramref name="node"/>.</summary>
    protected static RuleMatch At(SyntaxNode node, SyntaxToken token, string message) => new(node, message, Span: token.Span);
}

/// <summary>The nodes of a file by type, listed once per file.</summary>
public static class SyntaxNodes
{
    private static readonly ConditionalWeakTable<SyntaxNode, Index> Indexes = [];

    /// <summary>The nodes of type <typeparamref name="TNode"/> in the file, in document order, the root included.</summary>
    public static IReadOnlyList<TNode> Of<TNode>(SyntaxNode root)
        where TNode : SyntaxNode => Indexes.GetValue(root, static r => new Index(r)).Get<TNode>();

    private sealed class Index(SyntaxNode root)
    {
        private readonly Lazy<SyntaxNode[]> nodes = new(() => [.. root.DescendantNodesAndSelf()]);
        private readonly System.Collections.Concurrent.ConcurrentDictionary<Type, object> byType = new();

        public IReadOnlyList<TNode> Get<TNode>()
            where TNode : SyntaxNode => (IReadOnlyList<TNode>)byType.GetOrAdd(typeof(TNode), _ => nodes.Value.OfType<TNode>().ToArray());
    }
}
