using Lydius.Analyzers.Go.Syntax;

namespace Lydius.Analyzers.Go.Rules;

/// <summary>
/// A rule that looks at one node at a time: the analyzer walks each file once and hands the rule the nodes of the kinds
/// it asks for (ADR 0079).
/// </summary>
/// <param name="kinds">Node kinds of the go grammar, e.g. <c>call_expression</c>.</param>
public abstract class GoNodeRule(params string[] kinds) : IGoRule
{
    public virtual bool IncludesTests => true;

    public IEnumerable<GoRuleMatch> Analyze(GoSyntaxTree tree, CancellationToken ct)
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
    protected abstract GoRuleMatch? Check(GoNode node);

    protected static GoRuleMatch At(GoNode node, string message) => new(node, message);
}
