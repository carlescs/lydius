using Lydius.Analyzers.TypeScript.Syntax;

namespace Lydius.Analyzers.TypeScript.Rules;

/// <summary>
/// A rule that looks at one node at a time: the analyzer walks each file once and hands the rule the nodes of the kinds
/// it asks for (ADR 0079).
/// </summary>
/// <param name="kinds">Node kinds of the typescript grammar, e.g. <c>call_expression</c>.</param>
public abstract class TypeScriptNodeRule(params string[] kinds) : ITypeScriptRule
{
    public IEnumerable<TsRuleMatch> Analyze(TsSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var node in tree.Nodes(kinds))
        {
            ct.ThrowIfCancellationRequested();
            if (Check(node) is { } match)
            {
                yield return match;
            }
        }
    }

    /// <summary>The problem at <paramref name="node"/>, or null when there is none.</summary>
    protected abstract TsRuleMatch? Check(TsNode node);

    protected static TsRuleMatch At(TsNode node, string message) => new(node, message);
}
