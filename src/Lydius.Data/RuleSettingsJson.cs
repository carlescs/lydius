using System.Text.Json;
using Lydius.Core.Rules;

namespace Lydius.Data;

/// <summary>How <see cref="RuleSettings"/> are stored in their <c>jsonb</c> column.</summary>
internal static class RuleSettingsJson
{
    public static string Serialize(RuleSettings? settings) => JsonSerializer.Serialize(settings ?? []);

    public static RuleSettings Deserialize(string? json) =>
        string.IsNullOrEmpty(json) ? [] : JsonSerializer.Deserialize<RuleSettings>(json) ?? [];
}
