namespace Lydius.Core.Findings;

/// <summary>Where a finding was reported. Line numbers are for display only and never part of the fingerprint.</summary>
/// <param name="FilePath">Path relative to the workspace root, using forward slashes.</param>
/// <param name="StartLine">1-based start line, if known.</param>
/// <param name="EndLine">1-based end line, if known.</param>
public sealed record SourceLocation(string FilePath, int? StartLine = null, int? EndLine = null);

/// <summary>1-based inclusive line span within the finding's file, used when the snippet covers more than <see cref="SourceLocation"/>.</summary>
public sealed record LineRange(int StartLine, int EndLine);
