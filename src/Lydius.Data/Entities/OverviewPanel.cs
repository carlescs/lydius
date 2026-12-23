namespace Lydius.Data.Entities;

/// <summary>
/// One panel of a user's overview page (ADR 0080). Ids are the dashboard's ("projects", "scans"...).
/// <see cref="X"/> and <see cref="W"/> are in units across a grid of six, <see cref="Y"/> and <see cref="H"/> in rows.
/// </summary>
public sealed record OverviewPanel(string Id, int X, int Y, int W, int H, bool Hidden);
