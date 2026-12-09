using Lydius.Core.Findings;
using Lydius.Core.Rules;
using Lydius.Plugins;

namespace Lydius.Api.Rules;

/// <summary>
/// Checks a project's rule changes against the loaded plugins. Ids of rules that are not loaded (a plugin was removed) are
/// accepted only when the project already had them, so saving a project never loses settings for a plugin that comes back.
/// </summary>
internal static class RuleSettingsValidator
{
    public static Dictionary<string, string[]>? ValidateDisabledRules(IRuleRegistry registry, IReadOnlyList<string?> requested, IReadOnlyCollection<string> current)
    {
        var unknown = requested.Where(r => r is null || (registry.Find(r) is null && !current.Contains(r))).ToList();
        return unknown.Count == 0
            ? null
            : new() { ["disabledRules"] = [$"Unknown rules: {string.Join(", ", unknown.Select(r => r ?? "null"))}."] };
    }

    /// <summary>
    /// Checks severity overrides (rule id → severity; ADR 0048). Rules that are not loaded keep the override they had, even
    /// when the client leaves them out; dependency advisories cannot be overridden. With <paramref name="dropDefaults"/>, an
    /// override equal to the rule's own severity is not stored: the server-wide map does that, while a project keeps it,
    /// since it pins the rule's severity against a server-wide override.
    /// </summary>
    /// <returns>The overrides to store, or the errors by field (<c>severityOverrides.&lt;rule&gt;</c>).</returns>
    public static (SeverityOverrides? Overrides, Dictionary<string, string[]>? Errors) ValidateSeverityOverrides(
        IRuleRegistry registry, IReadOnlyDictionary<string, Severity> requested, IReadOnlyDictionary<string, Severity> current, bool dropDefaults)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        var overrides = new SeverityOverrides();
        foreach (var (ruleId, severity) in requested)
        {
            if (SeverityOverrideError(registry, ruleId, severity, current) is { } error)
            {
                errors[$"severityOverrides.{ruleId}"] = [error];
            }
            else if (registry.Find(ruleId) is not { } rule)
            {
                overrides[ruleId] = current[ruleId]; // a rule of a plugin that is not loaded: keep what it had
            }
            else if (!dropDefaults || rule.Severity != severity)
            {
                overrides[ruleId] = severity;
            }
        }

        foreach (var (ruleId, severity) in current)
        {
            if (registry.Find(ruleId) is null && !overrides.ContainsKey(ruleId))
            {
                overrides[ruleId] = severity;
            }
        }

        return errors.Count > 0 ? (null, errors) : (overrides, null);
    }

    /// <summary>Why one requested override cannot be stored, or null when it can.</summary>
    private static string? SeverityOverrideError(
        IRuleRegistry registry, string ruleId, Severity severity, IReadOnlyDictionary<string, Severity> current)
    {
        if (!Enum.IsDefined(severity))
        {
            return "Unknown severity.";
        }

        if (!SeverityOverrides.CanOverride(ruleId))
        {
            return "Dependency advisories keep the severity of each advisory.";
        }

        return registry.Find(ruleId) is null && !current.ContainsKey(ruleId) ? "Unknown rule." : null;
    }

    /// <returns>The settings to store, or the errors by field (<c>ruleSettings.&lt;rule&gt;.&lt;parameter&gt;</c>).</returns>
    public static (RuleSettings? Settings, Dictionary<string, string[]>? Errors) ValidateSettings(
        IRuleRegistry registry, RuleSettings requested, RuleSettings current)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        var settings = new RuleSettings();
        foreach (var (ruleId, values) in requested)
        {
            if (registry.Find(ruleId) is not { } rule)
            {
                if (current.TryGetValue(ruleId, out var kept))
                {
                    settings[ruleId] = kept; // a rule of a plugin that is not loaded: keep what it had
                }
                else
                {
                    errors[$"ruleSettings.{ruleId}"] = ["Unknown rule."];
                }

                continue;
            }

            var ruleValues = ValidateRule(ruleId, rule, values, errors);
            if (ruleValues.Count > 0)
            {
                settings[ruleId] = ruleValues;
            }
        }

        // Settings of rules that are not loaded survive even when the client, which cannot show them, leaves them out.
        foreach (var (ruleId, values) in current)
        {
            if (registry.Find(ruleId) is null && !settings.ContainsKey(ruleId))
            {
                settings[ruleId] = values;
            }
        }

        return errors.Count > 0 ? (null, errors) : (settings, null);
    }

    /// <summary>The values to store for one rule (those differing from their defaults); invalid ones go to <paramref name="errors"/>.</summary>
    private static Dictionary<string, System.Text.Json.JsonElement> ValidateRule(
        string ruleId, RuleDefinition rule, Dictionary<string, System.Text.Json.JsonElement>? values, Dictionary<string, string[]> errors)
    {
        var ruleValues = new Dictionary<string, System.Text.Json.JsonElement>(StringComparer.Ordinal);
        foreach (var (name, value) in values ?? [])
        {
            var parameter = rule.Parameters.FirstOrDefault(p => p.Name == name);
            if (parameter is null)
            {
                errors[$"ruleSettings.{ruleId}.{name}"] = ["Unknown parameter."];
            }
            else if (parameter.Validate(value) is { } error)
            {
                errors[$"ruleSettings.{ruleId}.{name}"] = [error];
            }
            else if (!parameter.Default.HasValue || !System.Text.Json.JsonElement.DeepEquals(parameter.Default.Value, value))
            {
                ruleValues[name] = value.Clone(); // defaults are not stored, so a changed default applies
            }
        }

        return ruleValues;
    }
}
