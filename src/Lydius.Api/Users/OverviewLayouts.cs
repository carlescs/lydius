using Lydius.Data.Entities;

namespace Lydius.Api.Users;

/// <summary>
/// What a saved overview layout may hold (ADR 0080). Panel ids are not checked against a list: the dashboard ignores
/// those it does not know, so a page from before or after an update can still save its layout.
/// </summary>
internal static class OverviewLayouts
{
    /// <summary>Far more than the page has; bounds what one user can store.</summary>
    public const int MaxPanels = 32;
    private const int MaxIdLength = 40;
    /// <summary>Units across the grid: a panel is a third, a half, two thirds or all of it.</summary>
    private const int GridUnits = 6;
    private const int MaxPanelRows = 4;
    /// <summary>Far below any real page; it only bounds what is stored.</summary>
    private const int MaxRow = 1000;
    private static readonly int[] Widths = [2, 3, 4, 6];
    /// <summary>Units a panel can start at: the left, a third, the half or two thirds.</summary>
    private static readonly int[] Starts = [0, 2, 3, 4];

    /// <summary>What is wrong with a layout sent by a client, or null.</summary>
    public static string? Validate(IReadOnlyList<OverviewPanel?> panels)
    {
        if (panels.Count > MaxPanels)
        {
            return $"At most {MaxPanels} panels.";
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var panel in panels)
        {
            if (panel is null || !IsId(panel.Id))
            {
                return $"Panel ids are 1 to {MaxIdLength} lowercase letters, digits or dashes.";
            }

            if (!ids.Add(panel.Id))
            {
                return $"Panel '{panel.Id}' is listed twice.";
            }

            if (!IsSize(panel))
            {
                return $"Panel '{panel.Id}' must be {string.Join(", ", Widths)} units wide and 1 to {MaxPanelRows} rows tall.";
            }

            if (!IsPlace(panel))
            {
                return $"Panel '{panel.Id}' is outside the grid.";
            }
        }

        return null;
    }

    private static bool IsId(string? id) =>
        id is { Length: > 0 and <= MaxIdLength } && id.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-');

    private static bool IsSize(OverviewPanel panel) => Widths.Contains(panel.W) && panel.H is >= 1 and <= MaxPanelRows;

    private static bool IsPlace(OverviewPanel panel) =>
        Starts.Contains(panel.X) && panel.X + panel.W <= GridUnits && panel.Y is >= 0 and <= MaxRow;
}
