using System.Text.Json;

namespace Lydius.Plugins;

/// <summary>
/// A project's values for one rule's parameters, given to rules whose constructor takes them. Missing or invalid values
/// fall back to the parameter's default.
/// </summary>
public sealed class RuleParameters
{
    private readonly Dictionary<string, JsonElement> values = new(StringComparer.Ordinal);

    public RuleParameters(IReadOnlyList<RuleParameterDefinition> definitions, IReadOnlyDictionary<string, JsonElement>? values = null)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        foreach (var definition in definitions)
        {
            if (values is not null && values.TryGetValue(definition.Name, out var value) && definition.Validate(value) is null)
            {
                this.values[definition.Name] = value.Clone();
            }
            else if (definition.Default is { } fallback)
            {
                this.values[definition.Name] = fallback;
            }
        }
    }

    public static RuleParameters Empty { get; } = new([]);

    /// <summary>The values in effect, defaults included.</summary>
    public IReadOnlyDictionary<string, JsonElement> Values => values;

    public int GetInt32(string name, int fallback) =>
        values.TryGetValue(name, out var value) && value.TryGetInt32(out var result) ? result : fallback;

    public double GetDouble(string name, double fallback) =>
        values.TryGetValue(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : fallback;

    public bool GetBoolean(string name, bool fallback) =>
        values.TryGetValue(name, out var value) && value.ValueKind is JsonValueKind.True or JsonValueKind.False ? value.GetBoolean() : fallback;

    public string? GetString(string name, string? fallback = null) =>
        values.TryGetValue(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : fallback;
}
