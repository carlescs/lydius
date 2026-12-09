using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// A property declared twice in the same block: the later one wins, so the earlier one is dead code, or the later one
/// was meant for another property. Fallbacks, the same property twice in a row with different values
/// (<c>display: -webkit-box; display: flex;</c>, <c>width: 100%; width: calc(100% - 1rem);</c>), are not reported.
/// Property names are compared ignoring case, custom properties (<c>--x</c>) as written.
/// </summary>
[LydiusRule(
    "css/duplicate-property",
    FindingKind.Sast,
    "Duplicate CSS property",
    Severity.Low,
    "A property declared more than once in the same rule, other than a fallback declared right before it.",
    HelpUri = "https://developer.mozilla.org/en-US/docs/Web/CSS/Cascade",
    Group = "Maintainability")]
public sealed class DuplicatePropertyRule : ICssRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var block in tree.Root.Descendants("block"))
        {
            ct.ThrowIfCancellationRequested();
            var seen = new Dictionary<string, WebNode>(StringComparer.Ordinal);
            WebNode? previous = null;
            foreach (var declaration in block.NamedChildren.Where(c => c.Kind == "declaration"))
            {
                if (Property(declaration) is not { } property)
                {
                    continue;
                }

                if (seen.TryGetValue(property, out var first)
                    && !(previous is not null && Property(previous) == property && Value(previous) != Value(declaration)))
                {
                    yield return new WebRuleMatch(
                        declaration,
                        $"{property} is already declared on line {first.StartLine} of this rule; this declaration overrides it. Remove one of them.");
                }

                seen.TryAdd(property, declaration);
                previous = declaration;
            }
        }
    }

    private static string? Property(WebNode declaration)
    {
        if (declaration.NamedChildren.FirstOrDefault(c => c.Kind == "property_name")?.Text is not { } name)
        {
            return null;
        }

        return name.StartsWith("--", StringComparison.Ordinal) ? name : name.ToLowerInvariant();
    }

    /// <summary>Everything after the property name, <c>!important</c> included.</summary>
    private static string Value(WebNode declaration)
    {
        var text = declaration.Text;
        var colon = text.IndexOf(':', StringComparison.Ordinal);
        return (colon < 0 ? text : text[(colon + 1)..]).Trim().TrimEnd(';').Trim();
    }
}
