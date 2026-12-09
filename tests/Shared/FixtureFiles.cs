namespace Lydius.Testing;

/// <summary>Builds a throwaway workspace from a fixture and extra files.</summary>
internal static class FixtureFiles
{
    /// <summary>Copies every file under <paramref name="source"/> into <paramref name="target"/>, keeping folders.</summary>
    public static void Copy(string source, string target)
    {
        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var destination = Path.Combine(target, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(file, destination);
        }
    }

    /// <summary>Writes <paramref name="content"/> to <paramref name="relativePath"/> under <paramref name="root"/>, creating folders.</summary>
    public static void Write(string root, string relativePath, string content)
    {
        var path = Path.Combine(root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }
}
