using System.Globalization;
using System.Text.RegularExpressions;

namespace Lydius.Rules.Java;

/// <summary>What a <c>java.util.Formatter</c> text asks for.</summary>
internal static partial class FormatText
{
    /// <summary>The number of values the text needs; null when it has a conversion that does not exist.</summary>
    public static int? Needed(string text)
    {
        var ordinary = 0;
        var highest = 0;
        foreach (Match match in Conversion().Matches(text))
        {
            var type = match.Groups["type"].Value;
            if (type is "n" or "%")
            {
                continue;
            }

            if (type.Length == 0 || !"bBhHsScCdoxXeEfgGaAtT".Contains(type[0], StringComparison.Ordinal))
            {
                return null;
            }

            if (match.Groups["index"].Success)
            {
                highest = Math.Max(highest, int.Parse(match.Groups["index"].Value, CultureInfo.InvariantCulture));
            }
            else if (!match.Groups["flags"].Value.Contains('<', StringComparison.Ordinal))
            {
                ordinary++;
            }
        }

        return Math.Max(ordinary, highest);
    }

    [GeneratedRegex(@"%(?:(?<index>\d+)\$)?(?<flags>[-#+ 0,(<]*)\d*(?:\.\d+)?(?<type>[A-Za-z%]|)", RegexOptions.CultureInvariant)]
    private static partial Regex Conversion();
}
