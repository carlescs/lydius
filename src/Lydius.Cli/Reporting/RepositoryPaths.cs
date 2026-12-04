namespace Lydius.Cli.Reporting;

/// <summary>Paths for code hosts, which want them relative to the repository root, not to the scanned directory.</summary>
internal static class RepositoryPaths
{
    /// <summary>
    /// What to put before paths relative to the scanned directory so they are relative to the repository root
    /// (<c>GITHUB_WORKSPACE</c>, <c>CI_PROJECT_DIR</c>); empty when the root is unknown, null when the scanned
    /// directory is outside it.
    /// </summary>
    public static string? Prefix(string? repositoryRoot, string scanRoot)
    {
        if (repositoryRoot is null)
        {
            return string.Empty;
        }

        var relative = Path.GetRelativePath(Path.GetFullPath(repositoryRoot), Path.GetFullPath(scanRoot));
        if (relative == ".")
        {
            return string.Empty;
        }

        return relative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relative)
            ? null
            : relative.Replace('\\', '/') + "/";
    }
}
