namespace Lydius.Plugins;

/// <summary>
/// Which rules a project runs (ADR 0020, 0069). A project stores two lists: <c>DisabledRules</c>, the rules on by default
/// that it turned off, and <c>EnabledRules</c>, the rules off by default (<see cref="RuleDefinition.EnabledByDefault"/>)
/// that it turned on. Everything else that reads the selection (the CLI, the upload, the dashboard) sees one list, the
/// rules that are off for the project, built here, so a client never needs to know which rules are off by default.
/// </summary>
public static class RuleSelection
{
    /// <summary>
    /// The catalog ids of the rules that are off for a project: those it turned off, plus every rule off by default that
    /// it did not turn on. Sorted, without duplicates.
    /// </summary>
    public static IReadOnlyList<string> DisabledRules(
        IRuleRegistry registry, IReadOnlyCollection<string> disabledRules, IReadOnlyCollection<string> enabledRules)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(disabledRules);
        ArgumentNullException.ThrowIfNull(enabledRules);
        var enabled = enabledRules.ToHashSet(StringComparer.Ordinal);
        return
        [
            .. disabledRules
                .Concat(registry.All.Where(r => !r.EnabledByDefault && !enabled.Contains(r.Id)).Select(r => r.Id))
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal),
        ];
    }

    /// <summary>
    /// Splits the rules a client wants off (the list <see cref="DisabledRules"/> returns, as edited) into the two lists a
    /// project stores. A rule off by default is turned on by leaving it out. Ids no loaded plugin knows stay turned on when
    /// they were and the client leaves them out (it cannot list them), so a plugin that comes back keeps its selection;
    /// unknown ids the client sends go to the disabled list.
    /// </summary>
    public static (List<string> DisabledRules, List<string> EnabledRules) Split(
        IRuleRegistry registry, IReadOnlyCollection<string> requestedOff, IReadOnlyCollection<string> currentEnabled)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(requestedOff);
        ArgumentNullException.ThrowIfNull(currentEnabled);
        var off = requestedOff.ToHashSet(StringComparer.Ordinal);

        var disabled = off.Where(id => registry.Find(id) is not { EnabledByDefault: false });
        var enabled = registry.All.Where(r => !r.EnabledByDefault && !off.Contains(r.Id)).Select(r => r.Id)
            .Concat(currentEnabled.Where(id => registry.Find(id) is null && !off.Contains(id)));

        return (Sorted(disabled), Sorted(enabled));
    }

    private static List<string> Sorted(IEnumerable<string> ids) => [.. ids.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];
}
