using Lydius.Core.Findings;

namespace Lydius.Data.Entities;

/// <summary>A finding as reported by one analysis (a snapshot; see <see cref="Issue"/> for the lifecycle).</summary>
public sealed class FindingRecord
{
    public long Id { get; set; }

    public Guid AnalysisId { get; set; }

    public required string Fingerprint { get; set; }

    public required string RuleId { get; set; }

    public FindingKind Kind { get; set; }

    /// <summary>True when the finding's rule marks security-sensitive code for review rather than a definite code issue.</summary>
    public bool IsSecurityHotspot { get; set; }

    /// <summary>True when the finding's rule reports a code smell (maintainability/design issue) rather than a bug or vulnerability.</summary>
    public bool IsCodeSmell { get; set; }

    public Severity Severity { get; set; }

    public required string FilePath { get; set; }

    public int? Line { get; set; }

    /// <summary>Last line when the finding spans several.</summary>
    public int? EndLine { get; set; }

    /// <summary>Line number of the first line of <see cref="SnippetHash"/>.</summary>
    public int? SnippetStartLine { get; set; }

    /// <summary>SHA-256 hash of the snippet text in <see cref="ContentBlob"/>, or null when no snippet was uploaded.</summary>
    public string? SnippetHash { get; set; }

    public ContentBlob? SnippetBlob { get; set; }

    /// <summary>SHA-256 hash of the dependency paths JSON in <see cref="ContentBlob"/>, or null.</summary>
    public string? DependencyPathsHash { get; set; }

    public ContentBlob? DependencyPathsBlob { get; set; }

    /// <summary>SHA-256 hash of the complexity breakdown JSON in <see cref="ContentBlob"/>, or null.</summary>
    public string? ComplexityHash { get; set; }

    public ContentBlob? ComplexityBlob { get; set; }

    public required string Message { get; set; }

    public string? HelpUri { get; set; }

    /// <summary>Not present in the baseline analysis.</summary>
    public bool IsNew { get; set; }
}
