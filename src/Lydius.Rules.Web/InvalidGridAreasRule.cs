using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// <c>grid-template-areas</c> with rows of different lengths, or with an area that is not a rectangle.
/// </summary>
[LydiusRule(
    "css/invalid-grid-areas",
    FindingKind.Sast,
    "Grid areas that do not fit",
    Severity.High,
    "grid-template-areas with rows of different lengths, or with an area that is not a rectangle.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-9442",
    Group = "Reliability")]
public sealed class InvalidGridAreasRule() : CssNodeRule("declaration")
{
    protected override WebRuleMatch? Check(WebNode node)
    {
        if (Css.Property(node) is not ("grid-template-areas" or "grid-template") || Css.IsDynamic(Css.Value(node)))
        {
            return null;
        }

        var rows = node.Descendants("string_value").Select(s => s.Text.Trim('"', '\'').Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToList();
        if (rows.Count == 0)
        {
            return null;
        }

        if (rows.Exists(r => r.Length != rows[0].Length) || rows[0].Length == 0)
        {
            return At(node, "Each row needs the same number of areas, or browsers ignore them all. Write . for an empty one.");
        }

        foreach (var area in rows.SelectMany(r => r).Where(a => a.Trim('.').Length > 0).Distinct(StringComparer.Ordinal))
        {
            var cells = rows.SelectMany((r, y) => r.Select((name, x) => (name, x, y))).Where(c => c.name == area).ToList();
            if (cells.Count != (cells.Max(c => c.x) - cells.Min(c => c.x) + 1) * (cells.Max(c => c.y) - cells.Min(c => c.y) + 1))
            {
                return At(node, $"The area {area} is no rectangle, so browsers ignore them all.");
            }
        }

        return null;
    }
}
