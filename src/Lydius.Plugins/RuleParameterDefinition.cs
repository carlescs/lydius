using System.Globalization;
using System.Text.Json;

namespace Lydius.Plugins;

/// <summary>A rule's setting, read from its <see cref="RuleParameterAttribute"/>; the dashboard builds its form control from it.</summary>
/// <param name="Name">Key of the value.</param>
/// <param name="Default">Value of a project that never set one.</param>
/// <param name="Minimum">Lowest value of a numeric parameter, if any.</param>
/// <param name="Maximum">Highest value of a numeric parameter, if any.</param>
/// <param name="Options">Values a <see cref="RuleParameterType.Choice"/> accepts.</param>
public sealed record RuleParameterDefinition(
    string Name,
    RuleParameterType Type,
    string Label,
    string Description,
    JsonElement? Default = null,
    double? Minimum = null,
    double? Maximum = null,
    IReadOnlyList<string>? Options = null)
{
    /// <summary>Why <paramref name="value"/> is not a valid value of this parameter, or null when it is.</summary>
    public string? Validate(JsonElement value)
    {
        switch (Type)
        {
            case RuleParameterType.Integer:
                return ValidateInteger(value);

            case RuleParameterType.Number:
                return value.ValueKind == JsonValueKind.Number ? ValidateRange(value.GetDouble()) : "Must be a number.";

            case RuleParameterType.Boolean:
                return value.ValueKind is JsonValueKind.True or JsonValueKind.False ? null : "Must be true or false.";

            case RuleParameterType.String:
                return value.ValueKind == JsonValueKind.String ? null : "Must be text.";

            case RuleParameterType.Choice:
                return value.ValueKind == JsonValueKind.String && (Options ?? []).Contains(value.GetString(), StringComparer.Ordinal)
                    ? null
                    : $"Must be one of: {string.Join(", ", Options ?? [])}.";

            default:
                return "Unknown parameter type.";
        }
    }

    private string? ValidateInteger(JsonElement value) =>
        value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var whole)
            ? ValidateRange(whole)
            : "Must be a whole number.";

    private string? ValidateRange(double value) =>
        (Minimum is { } min && value < min) || (Maximum is { } max && value > max)
            ? (Minimum, Maximum) switch
            {
                ({ } min2, { } max2) => $"Must be between {Format(min2)} and {Format(max2)}.",
                ({ } min2, null) => $"Must be at least {Format(min2)}.",
                (null, { } max2) => $"Must be at most {Format(max2)}.",
                _ => null,
            }
            : null;

    private static string Format(double value) => value.ToString(CultureInfo.InvariantCulture);
}
