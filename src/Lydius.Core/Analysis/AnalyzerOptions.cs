namespace Lydius.Core.Analysis;

/// <summary>Options shared by all analyzers. Extended as analyzers need more settings.</summary>
public sealed record AnalyzerOptions
{
    public static AnalyzerOptions Default { get; } = new();

    /// <summary>Glob patterns (relative to the workspace root) to skip.</summary>
    public IReadOnlyList<string> Exclude { get; init; } = [];
}
