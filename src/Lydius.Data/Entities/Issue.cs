using Lydius.Core.Findings;

namespace Lydius.Data.Entities;

public enum IssueStatus
{
    Open,
    Fixed,
    FalsePositive,
    WontFix,
}

/// <summary>A finding's lifecycle on one branch, keyed by fingerprint.</summary>
public sealed class Issue
{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public Guid BranchId { get; set; }

    public required string Fingerprint { get; set; }

    public required string RuleId { get; set; }

    /// <summary>Severity, path and message as last reported.</summary>
    public Severity Severity { get; set; }

    public required string FilePath { get; set; }

    public required string Message { get; set; }

    public IssueStatus Status { get; set; }

    public Guid FirstSeenAnalysisId { get; set; }

    public Guid LastSeenAnalysisId { get; set; }

    public Guid? FixedInAnalysisId { get; set; }
}
