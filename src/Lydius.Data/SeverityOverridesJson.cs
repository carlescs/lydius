using System.Text.Json;
using Lydius.Core.Rules;

namespace Lydius.Data;

/// <summary>How <see cref="SeverityOverrides"/> are stored in their <c>jsonb</c> columns (severities by name).</summary>
internal static class SeverityOverridesJson
{
    public static string Serialize(SeverityOverrides? overrides) => JsonSerializer.Serialize(overrides ?? []);

    public static SeverityOverrides Deserialize(string? json) =>
        string.IsNullOrEmpty(json) ? [] : JsonSerializer.Deserialize<SeverityOverrides>(json) ?? [];
}
