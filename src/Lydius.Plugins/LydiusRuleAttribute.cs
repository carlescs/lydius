using Lydius.Core.Findings;

namespace Lydius.Plugins;

/// <summary>Describes a rule: the only place its id, title, description, severity and help link are written.</summary>
/// <param name="id">Stable id, part of the fingerprint: never rename one.</param>
/// <param name="kind">What the rule finds; it also says which analyzer runs it.</param>
/// <param name="name">Short title, for the dashboard.</param>
/// <param name="severity">Default severity; a finding may override it.</param>
/// <param name="description">What it finds.</param>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class LydiusRuleAttribute(string id, FindingKind kind, string name, Severity severity, string description) : Attribute
{
    public string Id { get; } = id;

    public FindingKind Kind { get; } = kind;

    public string Name { get; } = name;

    public Severity Severity { get; } = severity;

    public string Description { get; } = description;

    /// <summary>Background, usually the CWE entry (an absolute URL).</summary>
    public string? HelpUri { get; init; }

    /// <summary>
    /// The group the rule belongs to within its plugin, such as <c>Injection</c> or <c>Accessibility</c>, so the dashboard
    /// lists related rules together; rules without one are listed after the groups (ADR 0051).
    /// </summary>
    public string? Group { get; init; }

    /// <summary>
    /// Whether the rule runs on a project that has not chosen (true, the default). A rule that is false runs only on the
    /// projects that turn it on, for checks too opinionated or noisy to impose on every project (ADR 0069).
    /// </summary>
    public bool EnabledByDefault { get; init; } = true;

    /// <summary>
    /// Whether findings of this rule are security hotspots (security-sensitive code to review) rather than code issues.
    /// </summary>
    public bool IsSecurityHotspot { get; init; }

    /// <summary>
    /// Whether findings of this rule are code smells (maintainability/design issues) rather than bugs or vulnerabilities.
    /// </summary>
    public bool IsCodeSmell { get; init; }
}
