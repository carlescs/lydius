namespace Lydius.Data.Entities;

/// <summary>
/// The code that fixed a finding of the baseline: what the fixing analysis's scan found where the finding's code was
/// (ADR 0040). One per fixing analysis and baseline finding.
/// </summary>
public sealed class FixSnippet
{
    /// <summary>The analysis that no longer reports the finding.</summary>
    public Guid AnalysisId { get; set; }

    /// <summary>The baseline's finding that was fixed.</summary>
    public long FindingId { get; set; }

    /// <summary>Line number of the first line of <see cref="SnippetHash"/>.</summary>
    public int? SnippetStartLine { get; set; }

    /// <summary>SHA-256 hash of the snippet text in <see cref="ContentBlob"/>; null when the file was removed.</summary>
    public string? SnippetHash { get; set; }

    public ContentBlob? SnippetBlob { get; set; }

    /// <summary>The finding's file no longer exists.</summary>
    public bool FileRemoved { get; set; }
}
