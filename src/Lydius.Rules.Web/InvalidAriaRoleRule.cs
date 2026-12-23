using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>role</c> values that name no WAI-ARIA role (typos such as <c>role="buton"</c>, abstract roles such as
/// <c>widget</c>): browsers ignore them, and the element keeps the role it had. A list of roles is fine when one of them
/// is known (the others are fallbacks). Roles come from WAI-ARIA 1.2 and 1.3, DPUB-ARIA and Graphics ARIA, compared
/// ignoring case; bound and interpolated values are left out.
/// </summary>
[LydiusRule(
    "html/invalid-aria-role",
    FindingKind.Sast,
    "Unknown ARIA role",
    Severity.Low,
    "role attributes with no valid WAI-ARIA role (WCAG 4.1.2).",
    HelpUri = "https://www.w3.org/TR/wai-aria-1.2/#role_definitions",
    Group = "Accessibility")]
public sealed class InvalidAriaRoleRule : IHtmlRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var element in tree.Elements())
        {
            ct.ThrowIfCancellationRequested();
            if (element.Attribute("role") is not { Value: { } value } attribute || value.Contains("{{", StringComparison.Ordinal))
            {
                continue;
            }

            var tokens = value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length > 0 && !tokens.Any(Aria.IsRole))
            {
                yield return new WebRuleMatch(
                    attribute.Node,
                    $"role=\"{value.Trim()}\" is not a WAI-ARIA role, so browsers ignore it (WCAG 4.1.2). Use a role from the WAI-ARIA specification, or a native element.");
            }
        }
    }
}
