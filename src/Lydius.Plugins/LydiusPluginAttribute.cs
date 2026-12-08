namespace Lydius.Plugins;

/// <summary>
/// Marks an assembly as a Lydius plugin: the CLI runs the rules in it (types with <see cref="LydiusRuleAttribute"/>) and the
/// server lists them, read from these attributes without running any of the plugin's code (ADR 0040).
/// </summary>
/// <param name="id">Stable id, e.g. <c>lydius.csharp</c>.</param>
/// <param name="name">Short title, for the dashboard.</param>
/// <param name="description">What its rules look for.</param>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false)]
public sealed class LydiusPluginAttribute(string id, string name, string description) : Attribute
{
    /// <summary>The plugin contract version hosts of this build understand.</summary>
    public const int CurrentApiVersion = 1;

    public string Id { get; } = id;

    public string Name { get; } = name;

    public string Description { get; } = description;

    /// <summary>The contract version the plugin was written for; hosts refuse plugins of another one.</summary>
    public int ApiVersion { get; init; } = CurrentApiVersion;
}
