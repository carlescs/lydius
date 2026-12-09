using System.Globalization;
using System.Text.RegularExpressions;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Rules inside an <c>@media (orientation: ...)</c> query that rotate an element by a quarter turn
/// (<c>transform: rotate(90deg)</c>, <c>rotate: -90deg</c>, <c>0.25turn</c>, ...): the usual way to force a page into
/// portrait or landscape, which locks out people whose device is mounted the other way. Other angles, and rotations
/// outside an orientation query, are left out.
/// </summary>
[LydiusRule(
    "css/orientation-lock",
    FindingKind.Sast,
    "Display orientation locked",
    Severity.Low,
    "Quarter-turn rotations inside @media (orientation) queries, which lock the page in one orientation (WCAG 1.3.4).",
    HelpUri = "https://www.w3.org/WAI/WCAG22/Understanding/orientation.html",
    Group = "Accessibility")]
public sealed partial class OrientationLockRule : ICssRule
{
    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var media in tree.Root.Descendants("media_statement"))
        {
            ct.ThrowIfCancellationRequested();
            if (!media.Descendants("feature_name").Any(f => string.Equals(f.Text, "orientation", StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            foreach (var declaration in media.Descendants("declaration"))
            {
                var property = declaration.NamedChildren.FirstOrDefault(c => c.Kind == "property_name")?.Text.ToLowerInvariant();
                var value = declaration.Text[(declaration.Text.IndexOf(':', StringComparison.Ordinal) + 1)..];
                var angles = property switch
                {
                    "transform" => RotateFunction().Matches(value).Select(m => m.Groups["angle"].Value),
                    "rotate" => Angle().Matches(value).Select(m => m.Value),
                    _ => [],
                };
                if (angles.Any(IsQuarterTurn))
                {
                    yield return new WebRuleMatch(
                        declaration,
                        "This rule turns the page a quarter turn for one orientation, which locks the display in portrait or landscape (WCAG 1.3.4). Let the layout adapt to both orientations instead.");
                }
            }
        }
    }

    /// <summary>Whether the angle is 90 or 270 degrees, modulo a full turn.</summary>
    private static bool IsQuarterTurn(string angle)
    {
        var match = Angle().Match(angle);
        if (!match.Success || !double.TryParse(match.Groups["number"].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            return false;
        }

        var degrees = match.Groups["unit"].Value.ToLowerInvariant() switch
        {
            "deg" => number,
            "grad" => number * 0.9,
            "rad" => number * 180 / Math.PI,
            "turn" => number * 360,
            _ => double.NaN,
        };
        var normalized = ((degrees % 360) + 360) % 360;
        return Math.Abs(normalized - 90) < 1 || Math.Abs(normalized - 270) < 1;
    }

    [GeneratedRegex(@"rotate(?:z)?\(\s*(?<angle>[^)]+?)\s*\)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RotateFunction();

    [GeneratedRegex(@"(?<number>[-+]?(?:\d+\.?\d*|\.\d+))(?<unit>deg|grad|rad|turn)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Angle();
}
