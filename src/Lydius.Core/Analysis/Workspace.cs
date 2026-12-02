using Microsoft.Extensions.FileSystemGlobbing;

namespace Lydius.Core.Analysis;

/// <summary>The checked-out repository being scanned.</summary>
/// <param name="RootPath">Absolute path to the repository root.</param>
public sealed record Workspace(string RootPath)
{
    /// <summary>Directories never scanned: VCS metadata, package caches and build output.</summary>
    public static IReadOnlySet<string> IgnoredDirectories { get; } =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".git", "node_modules", "bin", "obj", ".angular", ".vs" };

    /// <summary>Returns <paramref name="absolutePath"/> relative to the root, with forward slashes.</summary>
    public string GetRelativePath(string absolutePath) =>
        Path.GetRelativePath(RootPath, absolutePath).Replace('\\', '/');

    /// <summary>
    /// Finds files named <paramref name="fileName"/> anywhere in the workspace, skipping
    /// <see cref="IgnoredDirectories"/> and <see cref="AnalyzerOptions.Exclude"/> globs. Results are sorted.
    /// </summary>
    public IReadOnlyList<string> FindFiles(string fileName, AnalyzerOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(options);

        var excludes = new Matcher(StringComparison.OrdinalIgnoreCase);
        excludes.AddIncludePatterns(options.Exclude);

        var results = new List<string>();
        var pending = new Stack<string>();
        pending.Push(RootPath);

        while (pending.TryPop(out var directory))
        {
            foreach (var subdirectory in Directory.EnumerateDirectories(directory))
            {
                if (!IgnoredDirectories.Contains(Path.GetFileName(subdirectory)))
                {
                    pending.Push(subdirectory);
                }
            }

            var candidate = Path.Combine(directory, fileName);
            if (File.Exists(candidate) && (options.Exclude.Count == 0 || !excludes.Match(GetRelativePath(candidate)).HasMatches))
            {
                results.Add(candidate);
            }
        }

        results.Sort(StringComparer.Ordinal);
        return results;
    }
}
