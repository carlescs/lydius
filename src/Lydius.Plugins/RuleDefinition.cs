using Lydius.Core.Findings;

namespace Lydius.Plugins;

/// <summary>A rule as listed by the server and turned off or configured per project, read from its <see cref="LydiusRuleAttribute"/>.</summary>
/// <param name="Id">The rule id findings carry; for dependency advisories, <c>RuleCatalog.VulnerableDependencyId</c>.</param>
/// <param name="Name">Short title, for the dashboard.</param>
/// <param name="Description">What it finds.</param>
/// <param name="Severity">Default severity; null when each finding has its own (advisories).</param>
/// <param name="HelpUri">Background, usually the CWE entry.</param>
public sealed record RuleDefinition(
    string Id,
    FindingKind Kind,
    string Name,
    string Description,
    Severity? Severity,
    Uri? HelpUri = null)
{
    /// <summary>The plugin the rule comes from; null for the built-in dependency advisories.</summary>
    public string? PluginId { get; init; }

    /// <summary>The title of the plugin the rule comes from; null for the built-in dependency advisories.</summary>
    public string? PluginName { get; init; }

    /// <summary>The group the rule belongs to within its plugin (<see cref="LydiusRuleAttribute.Group"/>); null when it has none.</summary>
    public string? Group { get; init; }

    /// <summary>Settings each project may change (<see cref="RuleParameterAttribute"/>).</summary>
    public IReadOnlyList<RuleParameterDefinition> Parameters { get; init; } = [];

    /// <summary>
    /// Whether the rule runs on projects that have not chosen (<see cref="LydiusRuleAttribute.EnabledByDefault"/>); when
    /// false, a project runs it only once it turns it on (ADR 0069).
    /// </summary>
    public bool EnabledByDefault { get; init; } = true;

    /// <summary>
    /// Whether findings of this rule are security hotspots (<see cref="LydiusRuleAttribute.IsSecurityHotspot"/>).
    /// </summary>
    public bool IsSecurityHotspot { get; init; }

    /// <summary>
    /// Whether findings of this rule are code smells (<see cref="LydiusRuleAttribute.IsCodeSmell"/>).
    /// </summary>
    public bool IsCodeSmell { get; init; }
}
