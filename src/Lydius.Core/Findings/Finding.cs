using Lydius.Core.Dependencies;

namespace Lydius.Core.Findings;

/// <summary>A normalized result produced by any analyzer.</summary>
public sealed record Finding
{
    public required string RuleId { get; init; }

    public required FindingKind Kind { get; init; }

    /// <summary>True when the finding's rule marks security-sensitive code for review rather than a definite code issue.</summary>
    public bool IsSecurityHotspot { get; init; }

    /// <summary>True when the finding's rule reports a code smell (maintainability/design issue) rather than a bug or vulnerability.</summary>
    public bool IsCodeSmell { get; init; }

    public required Severity Severity { get; init; }

    public required string Message { get; init; }

    public required SourceLocation Location { get; init; }

    /// <summary>Stable identity across scans. See <see cref="Fingerprint"/>.</summary>
    public required Fingerprint Fingerprint { get; init; }

    /// <summary>Where to read more, e.g. the advisory page.</summary>
    public Uri? HelpUri { get; init; }

    /// <summary>
    /// For a vulnerable dependency: how it gets into the project. Each path starts at a direct dependency
    /// (or a local project) and ends at the vulnerable package; shortest first, at most
    /// <see cref="PackageRef.MaxPathsPerFinding"/>. Empty for other findings.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<PackageRef>> DependencyPaths { get; init; } = [];

    /// <summary>
    /// Overrides the lines extracted as a snippet when the finding's <see cref="Location"/> only marks part
    /// of the construct (for example, a method's parameter list while the snippet should show the full method).
    /// </summary>
    public LineRange? SnippetLines { get; init; }

    /// <summary>For complexity findings: the total, project maximum and each contributing point.</summary>
    public ComplexityBreakdown? Complexity { get; init; }
}
