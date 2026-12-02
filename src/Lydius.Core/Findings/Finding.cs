namespace Lydius.Core.Findings;

/// <summary>A normalized result produced by any analyzer.</summary>
public sealed record Finding
{
    public required string RuleId { get; init; }

    public required FindingKind Kind { get; init; }

    public required Severity Severity { get; init; }

    public required string Message { get; init; }

    public required SourceLocation Location { get; init; }

    /// <summary>Stable identity across scans. See <see cref="Fingerprint"/>.</summary>
    public required Fingerprint Fingerprint { get; init; }

    /// <summary>Where to read more, e.g. the advisory page.</summary>
    public Uri? HelpUri { get; init; }
}
