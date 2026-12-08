using System.Text.Json;

namespace Lydius.Core.Rules;

/// <summary>
/// A project's values for its rules' parameters: rule id → parameter name → value. Rules and parameters come from plugins,
/// which also say what values are valid; anything missing takes the parameter's default (ADR 0040).
/// </summary>
public sealed class RuleSettings : Dictionary<string, Dictionary<string, JsonElement>>
{
    public RuleSettings()
        : base(StringComparer.Ordinal)
    {
    }

    public RuleSettings(IDictionary<string, Dictionary<string, JsonElement>> values)
        : base(values, StringComparer.Ordinal)
    {
    }

    /// <summary>The values set for one rule, or null when none are.</summary>
    public IReadOnlyDictionary<string, JsonElement>? For(string ruleId) => TryGetValue(ruleId, out var values) ? values : null;
}
