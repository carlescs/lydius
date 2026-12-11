namespace Lydius.Core.Analysis;

/// <summary>Options shared by all analyzers. Extended as analyzers need more settings.</summary>
public sealed record AnalyzerOptions
{
    public static AnalyzerOptions Default { get; } = new();

    /// <summary>
    /// Glob patterns (relative to the workspace root) to skip: <c>--exclude</c> and the project's analysis exclusions
    /// (ADR 0060), matched as <see cref="PathExclusions"/> does.
    /// </summary>
    public IReadOnlyList<string> Exclude { get; init; } = [];

    /// <summary>Skip files that the workspace's <c>.gitignore</c> files ignore. On by default.</summary>
    public bool RespectGitIgnore { get; init; } = true;
}
