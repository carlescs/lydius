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

    public Severity Severity { get; set; }

    public required string FilePath { get; set; }

    public int? Line { get; set; }

    /// <summary>Last line when the finding spans several.</summary>
    public int? EndLine { get; set; }

    /// <summary>Line number of the first line of <see cref="Snippet"/>.</summary>
    public int? SnippetStartLine { get; set; }

    /// <summary>The lines around the finding as uploaded by the CLI (secrets masked), for the dashboard.</summary>
    public string? Snippet { get; set; }

    /// <summary>
    /// For a vulnerable dependency, how it gets into the project: the CLI's <c>dependencyPaths</c> as JSON
    /// (lists of <c>{ name, version }</c>), or null.
    /// </summary>
    public string? DependencyPaths { get; set; }

    /// <summary>
    /// For cyclomatic complexity findings, how the score was calculated: JSON of
    /// <see cref="Core.Findings.ComplexityBreakdown"/>, or null.
    /// </summary>
    public string? Complexity { get; set; }

    public required string Message { get; set; }

    public string? HelpUri { get; set; }

    /// <summary>Not present in the baseline analysis.</summary>
    public bool IsNew { get; set; }
}
