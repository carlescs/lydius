using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Numbers with a unit CSS does not have (<c>10pxx</c>, <c>2 rems</c> written <c>2rems</c>, <c>1.5sec</c>): the browser
/// drops the whole declaration. Units are compared ignoring case; the list covers CSS Values and Units level 4 and the
/// container query units.
/// </summary>
[LydiusRule(
    "css/unknown-unit",
    FindingKind.Sast,
    "Unknown CSS unit",
    Severity.Low,
    "Numbers with a unit that CSS does not define, which makes browsers ignore the declaration.",
    HelpUri = "https://developer.mozilla.org/en-US/docs/Web/CSS/CSS_Values_and_Units",
    Group = "Reliability")]
public sealed class UnknownUnitRule : ICssRule
{
    private static readonly HashSet<string> Units = new(StringComparer.OrdinalIgnoreCase)
    {
        "%",

        // Lengths: font-relative, viewport, container and absolute
        "em", "rem", "ex", "rex", "cap", "rcap", "ch", "rch", "ic", "ric", "lh", "rlh",
        "vw", "vh", "vi", "vb", "vmin", "vmax",
        "svw", "svh", "svi", "svb", "svmin", "svmax", "lvw", "lvh", "lvi", "lvb", "lvmin", "lvmax",
        "dvw", "dvh", "dvi", "dvb", "dvmin", "dvmax",
        "cqw", "cqh", "cqi", "cqb", "cqmin", "cqmax",
        "px", "cm", "mm", "q", "in", "pt", "pc",

        // Angles, times, frequencies, resolutions and flex
        "deg", "grad", "rad", "turn", "s", "ms", "hz", "khz", "dpi", "dpcm", "dppx", "x", "fr",
    };

    public IEnumerable<WebRuleMatch> Analyze(WebSyntaxTree tree, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(tree);
        foreach (var unit in tree.Nodes("unit"))
        {
            ct.ThrowIfCancellationRequested();
            if (!Units.Contains(unit.Text) && unit.Parent is { Kind: "integer_value" or "float_value" } number
                && !number.Ancestors().Any(a => a.Kind is "selectors" or "import_statement" || a.IsError))
            {
                yield return new WebRuleMatch(
                    number,
                    $"{number.Text} has the unit \"{unit.Text}\", which CSS does not have, so the browser ignores this declaration. Use a valid unit.");
            }
        }
    }
}
