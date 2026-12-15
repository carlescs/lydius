using System.Text.Json;
using Lydius.Core.Rules;

namespace Lydius.Data;

/// <summary>How <see cref="RuleStates"/> are stored in their <c>jsonb</c> columns (states by name).</summary>
internal static class RuleStatesJson
{
    public static string Serialize(RuleStates? states) => JsonSerializer.Serialize(states ?? []);

    public static RuleStates Deserialize(string? json) =>
        string.IsNullOrEmpty(json) ? [] : JsonSerializer.Deserialize<RuleStates>(json) ?? [];
}
