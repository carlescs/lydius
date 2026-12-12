namespace Lydius.Core.Analysis;

/// <summary>
/// Matches the paths a report (coverage, ESLint) names to files of the repository. Reports name files absolutely (where the tests ran,
/// which may be another machine or container), relative to the report, to the folder the tests ran in, or to
/// Cobertura's <c>&lt;sources&gt;</c>. What does not land on a repository file directly is matched by its trailing
/// path segments: the longest repository path the report's path ends with, or the one repository file whose path ends
/// with the report's, never a guess between several.
/// </summary>
public sealed class ReportPathResolver
{
    private readonly string root;
    private readonly HashSet<string> files;
    private readonly ILookup<string, string> byName;

    /// <param name="rootPath">The repository root.</param>
    /// <param name="repositoryFiles">The repository's files, relative to the root, with forward slashes.</param>
    public ReportPathResolver(string rootPath, IEnumerable<string> repositoryFiles)
    {
        root = Path.GetFullPath(rootPath);
        files = new HashSet<string>(repositoryFiles, StringComparer.Ordinal);
        byName = files.ToLookup(f => FileName(f), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>The file's path relative to the repository root, or null when it matches no file (or several).</summary>
    /// <param name="reportPath">The path as the report names it.</param>
    /// <param name="reportDirectory">The folder the report is in.</param>
    /// <param name="sourceRoots">Folders the report says its relative paths start from.</param>
    public string? Resolve(string reportPath, string reportDirectory, IReadOnlyList<string> sourceRoots)
    {
        var path = Normalize(reportPath);
        if (path.Length == 0)
        {
            return null;
        }

        var candidates = new List<string>();
        if (IsAbsolute(path))
        {
            candidates.Add(path);
        }
        else
        {
            candidates.AddRange(sourceRoots.Select(s => Join(Normalize(s), path)));
            candidates.Add(Join(Normalize(reportDirectory), path));
            candidates.Add(Join(Normalize(root), path));
        }

        foreach (var candidate in candidates)
        {
            if (InRepository(candidate) is { } direct)
            {
                return direct;
            }
        }

        foreach (var candidate in candidates.Append(path))
        {
            if (BySuffix(candidate) is { } matched)
            {
                return matched;
            }
        }

        return null;
    }

    /// <summary>The candidate relative to the root, when it is a repository file there.</summary>
    private string? InRepository(string candidate)
    {
        if (!IsAbsolute(candidate) || !OperatingSystem.IsWindows() && candidate.Length > 1 && candidate[1] == ':')
        {
            return null;
        }

        string full;
        try
        {
            full = Path.GetFullPath(candidate);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }

        var relative = Path.GetRelativePath(root, full).Replace('\\', '/');
        var outside = relative.StartsWith("../", StringComparison.Ordinal) || relative == ".." || Path.IsPathRooted(relative);
        return !outside && files.Contains(relative) ? relative : null;
    }

    private string? BySuffix(string candidate)
    {
        var segments = Segments(candidate);
        if (segments.Length == 0)
        {
            return null;
        }

        var sameName = byName[segments[^1]].ToList();

        // Repository paths the candidate ends with: the longest wins; two of the same length are a guess.
        var endsWith = sameName
            .Select(f => (File: f, Segments: Segments(f)))
            .Where(f => EndsWith(segments, f.Segments))
            .OrderByDescending(f => f.Segments.Length)
            .ToList();
        if (endsWith.Count > 0)
        {
            return endsWith.Count == 1 || endsWith[0].Segments.Length > endsWith[1].Segments.Length ? endsWith[0].File : null;
        }

        // A short relative path ("Services/Foo.cs") that ends exactly one repository path.
        var extended = sameName.Where(f => EndsWith(Segments(f), segments)).Take(2).ToList();
        return extended.Count == 1 ? extended[0] : null;
    }

    private static bool EndsWith(string[] path, string[] suffix)
    {
        if (suffix.Length > path.Length)
        {
            return false;
        }

        for (var i = 1; i <= suffix.Length; i++)
        {
            if (!string.Equals(path[^i], suffix[^i], StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    private static string[] Segments(string path) =>
        path.Split('/', StringSplitOptions.RemoveEmptyEntries).Where(s => s != ".").ToArray();

    private static string FileName(string path) => path[(path.LastIndexOf('/') + 1)..];

    /// <summary>Forward slashes, no <c>file://</c> scheme.</summary>
    private static string Normalize(string path)
    {
        var p = path.Trim().Replace('\\', '/');
        if (p.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
        {
            p = Uri.TryCreate(p, UriKind.Absolute, out var uri) ? uri.LocalPath.Replace('\\', '/') : p[7..];
        }

        return p;
    }

    /// <summary>Rooted here, or a Windows drive path (<c>C:/…</c>) from a report made on Windows.</summary>
    private static bool IsAbsolute(string path) =>
        path.StartsWith('/') || path.Length > 2 && char.IsAsciiLetter(path[0]) && path[1] == ':' && path[2] == '/';

    private static string Join(string directory, string path) =>
        directory.Length == 0 ? path : directory.TrimEnd('/') + "/" + path;
}
