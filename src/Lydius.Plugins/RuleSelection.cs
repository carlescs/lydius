using Lydius.Core.Rules;

namespace Lydius.Plugins;

/// <summary>
/// Which rules a project runs (ADR 0069): the project's state for a rule, else the server-wide one, else the rule's own
/// (<see cref="RuleDefinition.EnabledByDefault"/>). Everything that filters findings (the upload, the dashboard, the CLI
/// through <c>GET /api/project/rules</c>) uses <see cref="DisabledRules"/>, so they agree.
/// </summary>
public static class RuleSelection
{
    /// <summary>Whether <paramref name="rule"/> runs, given the server-wide and the project's states.</summary>
    public static bool IsEnabled(
        RuleDefinition rule, IReadOnlyDictionary<string, RuleState>? serverStates, IReadOnlyDictionary<string, RuleState>? projectStates)
    {
        ArgumentNullException.ThrowIfNull(rule);
        return StateOf(rule.Id, serverStates, projectStates) is { } state ? state == RuleState.Enabled : rule.EnabledByDefault;
    }

    /// <summary>
    /// The catalog ids of the rules that do not run on a project, sorted. Rules no loaded plugin lists are in it when a
    /// state turns them off, so their findings stay out even while their plugin is away.
    /// </summary>
    public static IReadOnlyList<string> DisabledRules(
        IRuleRegistry registry, IReadOnlyDictionary<string, RuleState>? serverStates, IReadOnlyDictionary<string, RuleState>? projectStates)
    {
        ArgumentNullException.ThrowIfNull(registry);
        var known = registry.All.Where(r => !IsEnabled(r, serverStates, projectStates)).Select(r => r.Id);
        var unknown = (serverStates?.Keys ?? []).Concat(projectStates?.Keys ?? [])
            .Where(id => registry.Find(id) is null && StateOf(id, serverStates, projectStates) == RuleState.Disabled);
        return [.. known.Concat(unknown).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];
    }

    private static RuleState? StateOf(
        string ruleId, IReadOnlyDictionary<string, RuleState>? serverStates, IReadOnlyDictionary<string, RuleState>? projectStates)
    {
        if (projectStates is not null && projectStates.TryGetValue(ruleId, out var project))
        {
            return project;
        }

        return serverStates is not null && serverStates.TryGetValue(ruleId, out var server) ? server : null;
    }
}
