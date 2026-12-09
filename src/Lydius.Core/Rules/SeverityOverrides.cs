using Lydius.Core.Findings;

namespace Lydius.Core.Rules;

/// <summary>
/// Severities that replace the ones rules report: rule id → severity. The server keeps one map for every project
/// and one per project, which wins over it; a rule in neither keeps the severity its plugin gives it (ADR 0048).
/// Dependency advisories are left alone: each carries the severity of its advisory.
/// </summary>
public sealed class SeverityOverrides : Dictionary<string, Severity>
{
    public SeverityOverrides()
        : base(StringComparer.Ordinal)
    {
    }

    public SeverityOverrides(IDictionary<string, Severity> values)
        : base(values, StringComparer.Ordinal)
    {
    }

    /// <summary>The server-wide overrides with the project's on top.</summary>
    public static SeverityOverrides Merge(IReadOnlyDictionary<string, Severity>? global, IReadOnlyDictionary<string, Severity>? project)
    {
        var merged = new SeverityOverrides();
        foreach (var (ruleId, severity) in global ?? new SeverityOverrides())
        {
            merged[ruleId] = severity;
        }

        foreach (var (ruleId, severity) in project ?? new SeverityOverrides())
        {
            merged[ruleId] = severity;
        }

        return merged;
    }

    /// <summary>Whether a rule's severity can be changed: every rule but the dependency advisories.</summary>
    public static bool CanOverride(string ruleId) => ruleId != RuleCatalog.VulnerableDependencyId;

    /// <summary>The severity a finding gets: the override of its rule, or the one it was reported with.</summary>
    public Severity Apply(FindingKind kind, string ruleId, Severity reported) =>
        kind != FindingKind.Sca && TryGetValue(ruleId, out var severity) ? severity : reported;
}
