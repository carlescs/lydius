using Microsoft.Extensions.FileSystemGlobbing;

namespace Lydius.Analyzers.Secrets;

/// <summary>
/// <c>.lydius-secrets-allowlist</c> at the workspace root. One entry per line, <c>#</c> starts a comment:
/// a 64-character fingerprint accepts that one finding; anything else is a path glob, relative to the
/// root, whose files are not scanned for secrets (e.g. <c>tests/fixtures/**</c>).
/// </summary>
public sealed class SecretsAllowlist
{
    public const string FileName = ".lydius-secrets-allowlist";

    /// <summary>A line containing this text is not reported, e.g. <c>key = "…" # lydius:allow</c>.</summary>
    public const string InlineMarker = "lydius:allow";

    private readonly Matcher paths = new(StringComparison.OrdinalIgnoreCase);
    private readonly bool hasPaths;

    private SecretsAllowlist(IEnumerable<string> globs, IReadOnlySet<string> fingerprints)
    {
        foreach (var glob in globs)
        {
            paths.AddInclude(glob);
            hasPaths = true;
        }

        Fingerprints = fingerprints;
    }

    public static SecretsAllowlist Empty { get; } = new([], new HashSet<string>());

    public IReadOnlySet<string> Fingerprints { get; }

    public static SecretsAllowlist Parse(string content)
    {
        ArgumentNullException.ThrowIfNull(content);

        var globs = new List<string>();
        var fingerprints = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var rawLine in content.Split('\n'))
        {
            var hash = rawLine.IndexOf('#', StringComparison.Ordinal);
            var line = (hash >= 0 ? rawLine[..hash] : rawLine).Trim();
            if (line.Length == 0)
            {
                continue;
            }

            if (line.Length == 64 && line.All(Uri.IsHexDigit))
            {
                fingerprints.Add(line);
            }
            else
            {
                globs.Add(line.TrimStart('/'));
            }
        }

        return new SecretsAllowlist(globs, fingerprints);
    }

    public static SecretsAllowlist Load(string workspaceRoot)
    {
        var path = Path.Combine(workspaceRoot, FileName);
        return File.Exists(path) ? Parse(File.ReadAllText(path)) : Empty;
    }

    /// <param name="relativePath">Forward slashes, relative to the workspace root.</param>
    public bool AllowsPath(string relativePath) => hasPaths && paths.Match(relativePath).HasMatches;
}
