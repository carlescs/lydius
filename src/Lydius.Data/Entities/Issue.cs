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

    public IssueStatus Status { get; set; }

    public Guid FirstSeenAnalysisId { get; set; }

    public Guid LastSeenAnalysisId { get; set; }

    public Guid? FixedInAnalysisId { get; set; }

    /// <summary>When the issue was dismissed (status false positive or won't fix); null otherwise.</summary>
    public DateTimeOffset? DismissedAt { get; set; }

    /// <summary>Who dismissed it: a user name, or <c>admin key</c>; kept when the user is deleted.</summary>
    public string? DismissedBy { get; set; }

    /// <summary>
    /// The analysis whose finding was dismissed: that analysis's page lists the dismissal (ADR 0045). Null while the
    /// issue is not dismissed, and for dismissals made before it was recorded.
    /// </summary>
    public Guid? DismissedInAnalysisId { get; set; }

    /// <summary>Why, in the dismisser's words.</summary>
    public string? DismissalComment { get; set; }

    public const int MaxDismissalCommentLength = 1000;
}
