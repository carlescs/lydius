using Microsoft.Extensions.FileSystemGlobbing;

namespace Lydius.Core.Analysis;

/// <summary>
/// Finds the reports other tools wrote for a scan to read (coverage, ESLint): those an option names (files or globs), or,
/// without one, the files with the names the tools give their reports, anywhere in the repository. Reports are usually
/// git-ignored build output, so <c>.gitignore</c> does not apply; <c>.git</c> and <c>node_modules</c> are never searched.
/// </summary>
public static class ReportFiles
{
    private static readonly HashSet<string> SkippedDirectories = new(StringComparer.OrdinalIgnoreCase) { ".git", "node_modules" };

    private static readonly EnumerationOptions Entries = new()
    {
        AttributesToSkip = FileAttributes.ReparsePoint,
        IgnoreInaccessible = true,
        RecurseSubdirectories = false,
    };

    /// <summary>The files named one of <paramref name="names"/> in the repository, sorted, leaving out <see cref="AnalyzerOptions.Exclude"/> globs.</summary>
    public static IReadOnlyList<string> Discover(Workspace workspace, AnalyzerOptions options, IReadOnlySet<string> names)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(names);
        var excludes = new PathExclusions(options.Exclude);

        var found = new List<string>();
        var pending = new Stack<string>();
        pending.Push(workspace.RootPath);
        while (pending.TryPop(out var directory))
        {
            foreach (var subdirectory in Directory.EnumerateDirectories(directory, "*", Entries)
                .Where(d => !SkippedDirectories.Contains(Path.GetFileName(d))))
            {
                pending.Push(subdirectory);
            }

            found.AddRange(Directory.EnumerateFiles(directory, "*", Entries).Where(f =>
                names.Contains(Path.GetFileName(f))
                && !excludes.IsExcluded(workspace.GetRelativePath(f))));
        }

        found.Sort(StringComparer.Ordinal);
        return found;
    }

    /// <summary>
    /// The reports the patterns name: each a file (absolute, or relative to the root) or a glob relative to the root
    /// (<c>**/TestResults/**/*.xml</c>). Patterns that match nothing are returned in <paramref name="unmatched"/>.
    /// </summary>
    public static IReadOnlyList<string> Find(Workspace workspace, IReadOnlyList<string> patterns, out IReadOnlyList<string> unmatched)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(patterns);
        var found = new SortedSet<string>(StringComparer.Ordinal);
        var missing = new List<string>();
        foreach (var pattern in patterns.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p.Trim()))
        {
            var file = Path.IsPathRooted(pattern) ? pattern : Path.Combine(workspace.RootPath, pattern);
            if (File.Exists(file))
            {
                found.Add(Path.GetFullPath(file));
                continue;
            }

            var matcher = new Matcher(StringComparison.OrdinalIgnoreCase);
            matcher.AddInclude(pattern.Replace('\\', '/'));
            matcher.AddExcludePatterns(["**/node_modules/**", "**/.git/**"]);
            var matches = matcher.GetResultsInFullPath(workspace.RootPath).ToList();
            if (matches.Count == 0)
            {
                missing.Add(pattern);
            }

            found.UnionWith(matches.Select(Path.GetFullPath));
        }

        unmatched = missing;
        return [.. found];
    }
}
