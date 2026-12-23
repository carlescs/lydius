using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>aria-*</c> attributes that WAI-ARIA does not define, usually typos (<c>aria-labeledby</c>,
/// <c>aria-role</c>, <c>aria-hiden</c>): browsers ignore them, so the label or state never reaches screen readers.
/// Written attributes and attribute bindings (<c>[attr.aria-x]</c>, <c>:aria-x</c>) are checked, ignoring case,
/// against WAI-ARIA 1.2 and 1.3.
/// </summary>
[LydiusRule(
    "html/unknown-aria-attribute",
    FindingKind.Sast,
    "Unknown ARIA attribute",
    Severity.Low,
    "aria-* attributes that WAI-ARIA does not define, such as aria-labeledby (WCAG 4.1.2).",
    HelpUri = "https://www.w3.org/TR/wai-aria-1.2/#state_prop_def",
    Group = "Accessibility")]
public sealed class UnknownAriaAttributeRule : IHtmlRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var element in tree.Elements())
        {
            ct.ThrowIfCancellationRequested();
            foreach (var attribute in element.Attributes)
            {
                var name = AttributeName(attribute.Name);
                if (name.StartsWith("aria-", StringComparison.OrdinalIgnoreCase) && !Aria.IsAttribute(name))
                {
                    yield return new WebRuleMatch(
                        attribute.Node,
                        $"{name} is not a WAI-ARIA attribute, so browsers ignore it (WCAG 4.1.2). Check the spelling (aria-labelledby has two Ls).");
                }
            }
        }
    }

    /// <summary>The attribute a binding sets (<c>[attr.aria-x]</c>, <c>attr.aria-x</c>, <c>:aria-x</c>, <c>v-bind:aria-x</c>), or the name as written.</summary>
    private static string AttributeName(string name)
    {
        if (name.Length > 2 && name[0] == '[' && name[^1] == ']')
        {
            name = name[1..^1];
        }

        foreach (var prefix in (string[])["attr.", "v-bind:", "bind-", ":"])
        {
            if (name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return name[prefix.Length..];
            }
        }

        return name;
    }
}
