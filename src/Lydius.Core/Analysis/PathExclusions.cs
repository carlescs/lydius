using Microsoft.Extensions.FileSystemGlobbing;

namespace Lydius.Core.Analysis;

/// <summary>
/// Glob patterns of repository paths left out, as a project sets them on the server for analysis or for coverage
/// (ADR 0060), and as <c>lydius scan --exclude</c> takes them. The CLI and the server match paths with this one class, so
/// they agree on what a pattern means: <see cref="Matcher"/> globs (<c>*</c>, <c>**</c>), relative to the repository root,
/// ignoring case; a pattern without a slash matches that name in any folder (<c>*.Designer.cs</c> is
/// <c>**/*.Designer.cs</c>), and a pattern ending in <c>/</c> matches everything under that folder.
/// </summary>
public sealed class PathExclusions
{
    public const int MaxPatterns = 200;

    public const int MaxPatternLength = 500;

    private readonly Matcher matcher = new(StringComparison.OrdinalIgnoreCase);

    public PathExclusions(IEnumerable<string>? patterns)
    {
        Patterns = Normalize(patterns ?? []);
        matcher.AddIncludePatterns(Patterns.Select(Expand));
    }

    public static PathExclusions None { get; } = new([]);

    /// <summary>The patterns, normalized (see <see cref="Normalize"/>).</summary>
    public IReadOnlyList<string> Patterns { get; }

    public bool IsEmpty => Patterns.Count == 0;

    /// <summary>True when <paramref name="relativePath"/> (forward or back slashes) matches a pattern.</summary>
    public bool IsExcluded(string relativePath)
    {
        if (IsEmpty || string.IsNullOrEmpty(relativePath))
        {
            return false;
        }

        return matcher.Match(NormalizePath(relativePath)).HasMatches;
    }

    /// <summary>
    /// Trimmed patterns with forward slashes and without a leading <c>./</c> or <c>/</c>, blanks and comments
    /// (<c>#</c>) left out, each once, in their original order.
    /// </summary>
    public static IReadOnlyList<string> Normalize(IEnumerable<string?> patterns)
    {
        ArgumentNullException.ThrowIfNull(patterns);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var result = new List<string>();
        foreach (var raw in patterns)
        {
            var pattern = NormalizePattern(raw);
            if (pattern.Length > 0 && !pattern.StartsWith('#') && seen.Add(pattern))
            {
                result.Add(pattern);
            }
        }

        return result;
    }

    /// <summary>Why <paramref name="patterns"/> cannot be saved; null when they can.</summary>
    public static string? Validate(IReadOnlyList<string?> patterns)
    {
        ArgumentNullException.ThrowIfNull(patterns);
        if (patterns.Any(p => p is null))
        {
            return "Patterns cannot be null.";
        }

        var normalized = Normalize(patterns);
        if (normalized.Count > MaxPatterns)
        {
            return $"At most {MaxPatterns} patterns.";
        }

        if (normalized.FirstOrDefault(p => p.Length > MaxPatternLength) is { } tooLong)
        {
            return $"'{tooLong[..40]}…' is longer than {MaxPatternLength} characters.";
        }

        if (normalized.FirstOrDefault(p => p.Split('/').Contains("..")) is { } outside)
        {
            return $"'{outside}' points outside the repository; patterns are relative to its root.";
        }

        if (normalized.FirstOrDefault(p => p.Any(char.IsControl)) is { } control)
        {
            return $"'{control}' contains control characters.";
        }

        return null;
    }

    private static string NormalizePattern(string? raw)
    {
        var pattern = (raw ?? string.Empty).Trim().Replace('\\', '/');
        while (pattern.StartsWith("./", StringComparison.Ordinal))
        {
            pattern = pattern[2..];
        }

        return pattern.TrimStart('/');
    }

    private static string NormalizePath(string path)
    {
        var normalized = path.Replace('\\', '/');
        while (normalized.StartsWith("./", StringComparison.Ordinal))
        {
            normalized = normalized[2..];
        }

        return normalized.TrimStart('/');
    }

    /// <summary>The <see cref="Matcher"/> pattern: a folder (<c>dist/</c>) is everything under it; a bare name is in any folder.</summary>
    private static string Expand(string pattern)
    {
        if (pattern.EndsWith('/'))
        {
            pattern += "**";
        }

        return pattern.Contains('/', StringComparison.Ordinal) ? pattern : "**/" + pattern;
    }
}
