using Lydius.Analyzers.Web.Syntax;

namespace Lydius.Analyzers.Web.Rules;

/// <summary>
/// A CSS rule that looks at one node at a time: the analyzer walks each file once and hands the rule the nodes of the kinds
/// it asks for (ADR 0079).
/// </summary>
/// <param name="kinds">Node kinds of the css grammar, e.g. <c>declaration</c>.</param>
public abstract class CssNodeRule(params string[] kinds) : ICssRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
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
    protected abstract WebRuleMatch? Check(WebNode node);

    protected static WebRuleMatch At(WebNode node, string message) => new(node, message);
}
