using System.Globalization;
using System.Text.RegularExpressions;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>color</c> and <c>background-color</c> in the same rule with a contrast under 4.5 to 1 (3 to 1 for large text),
/// for colors written as hex, <c>rgb()</c> or <c>white</c> and <c>black</c>.
/// </summary>
[LydiusRule(
    "css/low-contrast",
    FindingKind.Sast,
    "Text with too little contrast",
    Severity.Medium,
    "color and background-color in the same rule with a contrast under 4.5 to 1 (3 to 1 for large text), for colors written as hex, rgb() or white and black.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-7924",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed partial class LowContrastRule() : CssNodeRule("declaration")
{
    protected override WebRuleMatch? Check(WebNode node)
    {
        if (Css.Property(node) != "color" || Color(Css.Value(node)) is not { } text)
        {
            return null;
        }

        var declarations = Css.Declarations(node.Parent);
        if (declarations.FindLast(d => Css.Property(d) is "background-color" or "background") is not { } other || Color(Css.Value(other)) is not { } background || Css.Selectors(Css.Owner(node)).Contains("disabled", StringComparison.OrdinalIgnoreCase)
            || declarations.Exists(d => Css.Property(d) is "opacity" or "background-image" or "display" && Css.Value(d) is "0" or "none" || Css.Property(d) == "background-image"))
        {
            return null;
        }

        var (light, dark) = (Math.Max(Luminance(text), Luminance(background)), Math.Min(Luminance(text), Luminance(background)));
        var contrast = (light + 0.05) / (dark + 0.05);
        var isLarge = declarations.Exists(d => Css.Property(d) == "font-size" && Large().IsMatch(Css.Value(d)));
        if (contrast < (isLarge ? 3 : 4.5))
        {
            return At(node, string.Create(CultureInfo.InvariantCulture, $"The contrast with the background is {contrast:0.0} to 1; readers need {(isLarge ? "3" : "4.5")} to 1."));
        }

        return null;
    }

    private static double Luminance((int R, int G, int B) color) => 0.2126 * Channel(color.R) + 0.7152 * Channel(color.G) + 0.0722 * Channel(color.B);

    private static double Channel(int value) => value / 255.0 is var c && c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);

    private static (int R, int G, int B)? Color(string value)
    {
        value = value.ToLowerInvariant();
        if (value is "white" or "black")
        {
            return value == "white" ? (255, 255, 255) : (0, 0, 0);
        }

        if (Hex().Match(value) is { Success: true } hex)
        {
            var digits = hex.Groups[1].Value.Length == 3 ? string.Concat(hex.Groups[1].Value.Select(c => $"{c}{c}")) : hex.Groups[1].Value;
            return (Convert.ToInt32(digits[..2], 16), Convert.ToInt32(digits[2..4], 16), Convert.ToInt32(digits[4..], 16));
        }

        return Rgb().Match(value) is { Success: true } rgb ? (Part(rgb, 1), Part(rgb, 2), Part(rgb, 3)) : null;
    }

    private static int Part(Match match, int group) => Math.Min(255, int.Parse(match.Groups[group].Value, NumberStyles.None, CultureInfo.InvariantCulture));

    [GeneratedRegex("^#([0-9a-f]{3}|[0-9a-f]{6})$", RegexOptions.CultureInvariant)]
    private static partial Regex Hex();

    [GeneratedRegex(@"^rgb\(\s*(\d{1,3})[\s,]+(\d{1,3})[\s,]+(\d{1,3})\s*\)$", RegexOptions.CultureInvariant)]
    private static partial Regex Rgb();

    [GeneratedRegex(@"^(?:2[4-9]|[3-9]\d|\d{3,})px$|^(?:1\.[5-9]\d*|[2-9](?:\.\d+)?)r?em$", RegexOptions.CultureInvariant)]
    private static partial Regex Large();
}
