namespace Lydius.Core.Analysis;

/// <summary>The checked-out repository being scanned.</summary>
/// <param name="RootPath">Absolute path to the repository root.</param>
public sealed record Workspace(string RootPath)
{
    /// <summary>Returns <paramref name="absolutePath"/> relative to the root, with forward slashes.</summary>
    public string GetRelativePath(string absolutePath) =>
        Path.GetRelativePath(RootPath, absolutePath).Replace('\\', '/');
}
