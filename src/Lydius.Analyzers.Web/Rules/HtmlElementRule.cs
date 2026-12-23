using Lydius.Analyzers.Web.Syntax;

namespace Lydius.Analyzers.Web.Rules;

/// <summary>An HTML rule that looks at one element at a time (ADR 0079).</summary>
public abstract class HtmlElementRule : IHtmlRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var element in tree.Elements())
        {
            ct.ThrowIfCancellationRequested();
            if (Check(element) is { } match)
            {
                yield return match;
            }
        }
    }

    /// <summary>The problem with <paramref name="element"/>, or null when there is none.</summary>
    protected abstract WebRuleMatch? Check(HtmlElement element);

    protected static WebRuleMatch At(WebNode node, string message) => new(node, message);
}
