using System.Text.Json;
using Lydius.Data.Entities;

namespace Lydius.Data;

/// <summary>How a user's <see cref="OverviewPanel"/>s are stored in their <c>jsonb</c> column (ADR 0080).</summary>
internal static class OverviewLayoutJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string? Serialize(List<OverviewPanel>? panels) =>
        panels is null ? null : JsonSerializer.Serialize(panels, Options);

    public static List<OverviewPanel>? Deserialize(string? json) =>
        string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<List<OverviewPanel>>(json, Options);
}
