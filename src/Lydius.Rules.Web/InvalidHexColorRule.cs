using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Hex colors with a digit too many or too few (<c>#12345</c>, <c>#fffffff</c>): only 3, 4, 6 and 8 digits are valid,
/// so the browser drops the whole declaration and the element keeps whatever color it inherited.
/// </summary>
[LydiusRule(
    "css/invalid-hex-color",
    FindingKind.Sast,
    "Invalid hex color",
    Severity.Low,
    "Hex colors that do not have 3, 4, 6 or 8 digits, which browsers ignore.",
    HelpUri = "https://developer.mozilla.org/en-US/docs/Web/CSS/hex-color",
    Group = "Reliability")]
public sealed class InvalidHexColorRule : ICssRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var color in tree.Root.Descendants("color_value"))
        {
            ct.ThrowIfCancellationRequested();
            var digits = color.Text.TrimStart('#');
            if (digits.Length is not (3 or 4 or 6 or 8) && digits.All(char.IsAsciiHexDigit))
            {
                yield return new WebRuleMatch(
                    color,
                    $"{color.Text} has {digits.Length} digits; a hex color needs 3, 4, 6 or 8, so the browser ignores this declaration. Fix the value.");
            }
        }
    }
}
