using Lydius.Core.Findings;
using Lydius.Core.Rules;

namespace Lydius.Plugins;

/// <summary>The rules a host knows: the built-in dependency advisories plus every loaded plugin's rules.</summary>
public interface IRuleRegistry
{
    IReadOnlyList<RuleDefinition> All { get; }

    IReadOnlyList<PluginInfo> Plugins { get; }

    IReadOnlyList<PluginProblem> Problems { get; }

    RuleDefinition? Find(string id);
}

/// <summary>An immutable <see cref="IRuleRegistry"/> built from a <see cref="PluginCatalog"/>.</summary>
public sealed class RuleRegistry : IRuleRegistry
{
    /// <summary>Stands for every dependency advisory; built in, as SCA findings carry the advisory id as their rule id.</summary>
    public static RuleDefinition VulnerableDependency { get; } = new(
        RuleCatalog.VulnerableDependencyId,
        FindingKind.Sca,
        "Vulnerable dependency",
        "NuGet and npm packages in lockfiles with a known OSV advisory. Each finding takes the advisory's id and severity.",
        null,
        new("https://osv.dev/"));

    private readonly Dictionary<string, RuleDefinition> byId;

    public RuleRegistry(PluginCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        Plugins = catalog.Plugins;
        Problems = catalog.Problems;
        All = [VulnerableDependency, .. catalog.Plugins.SelectMany(p => p.Rules)];
        byId = All.ToDictionary(r => r.Id, StringComparer.Ordinal);
    }

    public static RuleRegistry Empty { get; } = new(PluginCatalog.Empty);

    public IReadOnlyList<RuleDefinition> All { get; }

    public IReadOnlyList<PluginInfo> Plugins { get; }

    public IReadOnlyList<PluginProblem> Problems { get; }

    public RuleDefinition? Find(string id) => byId.GetValueOrDefault(id);
}

/// <summary>Lookups shared by every registry.</summary>
public static class RuleRegistryExtensions
{
    /// <summary>The documentation URL for a finding's rule, or null when none is known.</summary>
    public static string? DefaultHelpUri(this IRuleRegistry registry, FindingKind kind, string ruleId)
    {
        ArgumentNullException.ThrowIfNull(registry);
        return kind == FindingKind.Sca ? RuleCatalog.AdvisoryHelpUri(ruleId) : registry.Find(ruleId)?.HelpUri?.AbsoluteUri;
    }
}
