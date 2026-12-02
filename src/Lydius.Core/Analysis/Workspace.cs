using Microsoft.Extensions.FileSystemGlobbing;

namespace Lydius.Core.Analysis;

/// <summary>The checked-out repository being scanned.</summary>
/// <param name="RootPath">Absolute path to the repository root.</param>
public sealed record Workspace(string RootPath)
{
    /// <summary>Directories never scanned: VCS metadata, package caches and build output.</summary>
    public static IReadOnlySet<string> IgnoredDirectories { get; } =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".git", "node_modules", "bin", "obj", ".angular", ".vs" };

    private static readonly EnumerationOptions Entries = new()
    {
        // Skip symbolic links: they can point outside the workspace or form cycles.
        AttributesToSkip = FileAttributes.ReparsePoint,
        IgnoreInaccessible = true,
        RecurseSubdirectories = false,
    };

    /// <summary>Returns <paramref name="absolutePath"/> relative to the root, with forward slashes.</summary>
    public string GetRelativePath(string absolutePath) =>
        Path.GetRelativePath(RootPath, absolutePath).Replace('\\', '/');

    /// <summary>
    /// Every file in the workspace, sorted, skipping <see cref="IgnoredDirectories"/>, symbolic links,
    /// <see cref="AnalyzerOptions.Exclude"/> globs and, unless <see cref="AnalyzerOptions.RespectGitIgnore"/>
    /// is off, whatever the workspace's <c>.gitignore</c> files and <c>.git/info/exclude</c> ignore.
    /// </summary>
    public IReadOnlyList<string> EnumerateFiles(AnalyzerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var excludes = new Matcher(StringComparison.OrdinalIgnoreCase);
        excludes.AddIncludePatterns(options.Exclude);
        bool Excluded(string relativePath) => options.Exclude.Count > 0 && excludes.Match(relativePath).HasMatches;

        var rootRules = new List<GitIgnore>();
        if (options.RespectGitIgnore)
        {
            AddIfPresent(rootRules, string.Empty, Path.Combine(RootPath, ".git", "info", "exclude"));
        }

        var results = new List<string>();
        var pending = new Stack<(string Directory, IReadOnlyList<GitIgnore> Rules)>();
        pending.Push((RootPath, rootRules));

        while (pending.TryPop(out var current))
        {
            var rules = current.Rules;
            var relativeDirectory = current.Directory == RootPath ? string.Empty : GetRelativePath(current.Directory);
            if (options.RespectGitIgnore)
            {
                var own = new List<GitIgnore>(rules);
                if (AddIfPresent(own, relativeDirectory, Path.Combine(current.Directory, ".gitignore")))
                {
                    rules = own;
                }
            }

            foreach (var subdirectory in Directory.EnumerateDirectories(current.Directory, "*", Entries))
            {
                var relative = GetRelativePath(subdirectory);
                if (!IgnoredDirectories.Contains(Path.GetFileName(subdirectory))
                    && !IsIgnored(rules, relative, isDirectory: true))
                {
                    pending.Push((subdirectory, rules));
                }
            }

            foreach (var file in Directory.EnumerateFiles(current.Directory, "*", Entries))
            {
                var relative = GetRelativePath(file);
                if (!IsIgnored(rules, relative, isDirectory: false) && !Excluded(relative))
                {
                    results.Add(file);
                }
            }
        }

        results.Sort(StringComparer.Ordinal);
        return results;
    }

    /// <summary>Files named <paramref name="fileName"/> anywhere in the workspace, filtered like <see cref="EnumerateFiles"/>.</summary>
    public IReadOnlyList<string> FindFiles(string fileName, AnalyzerOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        return [.. EnumerateFiles(options).Where(path => string.Equals(Path.GetFileName(path), fileName, StringComparison.Ordinal))];
    }

    /// <summary>Deeper files and later lines win, as in git.</summary>
    private static bool IsIgnored(IReadOnlyList<GitIgnore> rules, string relativePath, bool isDirectory)
    {
        for (var i = rules.Count - 1; i >= 0; i--)
        {
            if (rules[i].Match(relativePath, isDirectory) is { } ignored)
            {
                return ignored;
            }
        }

        return false;
    }

    private static bool AddIfPresent(List<GitIgnore> rules, string relativeDirectory, string path)
    {
        if (!File.Exists(path))
        {
            return false;
        }

        var parsed = GitIgnore.Parse(relativeDirectory, File.ReadAllText(path));
        if (parsed.IsEmpty)
        {
            return false;
        }

        rules.Add(parsed);
        return true;
    }
}
