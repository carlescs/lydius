using Lydius.Analyzers.Sca.Lockfiles;
using Lydius.Core.Analysis;
using Lydius.Core.Dependencies;

namespace Lydius.Analyzers.Sca;

/// <summary>Dependencies found in a workspace, plus lockfiles that could not be read.</summary>
/// <param name="Graphs">Each lockfile's dependency graph, by manifest path.</param>
public sealed record CollectedDependencies(
    IReadOnlyList<Dependency> Dependencies,
    IReadOnlyList<string> Problems,
    IReadOnlyDictionary<string, DependencyGraph> Graphs);

/// <summary>
/// Discovers lockfiles in a workspace and parses them. A .NET project without a <c>packages.lock.json</c>
/// is read from the <c>obj/project.assets.json</c> a restore leaves next to it, under the project file's path.
/// </summary>
public static class DependencyCollector
{
    public static async Task<CollectedDependencies> CollectAsync(Workspace workspace, AnalyzerOptions options, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        var dependencies = new List<Dependency>();
        var problems = new List<string>();
        var graphs = new Dictionary<string, DependencyGraph>(StringComparer.Ordinal);

        foreach (var path in workspace.FindFiles(NuGetLockfileParser.FileName, options))
        {
            var relative = workspace.GetRelativePath(path);
            await ParseAsync(relative, problems, dependencies, graphs, async () =>
                NuGetLockfileParser.Read(await File.ReadAllTextAsync(path, ct).ConfigureAwait(false), relative)).ConfigureAwait(false);
        }

        foreach (var project in workspace.EnumerateFiles(options).Where(IsProjectFile))
        {
            var directory = Path.GetDirectoryName(project)!;
            var assets = Path.Combine(directory, "obj", NuGetAssetsFileParser.FileName);
            if (File.Exists(Path.Combine(directory, NuGetLockfileParser.FileName)) || !File.Exists(assets))
            {
                continue;
            }

            var relative = workspace.GetRelativePath(project);
            await ParseAsync(relative, problems, dependencies, graphs, async () =>
                NuGetAssetsFileParser.Read(await File.ReadAllTextAsync(assets, ct).ConfigureAwait(false), relative)).ConfigureAwait(false);
        }

        foreach (var path in workspace.FindFiles(NpmLockfileParser.FileName, options))
        {
            var relative = workspace.GetRelativePath(path);
            var packageJsonPath = Path.Combine(Path.GetDirectoryName(path)!, "package.json");
            await ParseAsync(relative, problems, dependencies, graphs, async () =>
            {
                var lockfile = await File.ReadAllTextAsync(path, ct).ConfigureAwait(false);
                var packageJson = File.Exists(packageJsonPath)
                    ? await File.ReadAllTextAsync(packageJsonPath, ct).ConfigureAwait(false)
                    : null;
                return NpmLockfileParser.Read(lockfile, relative, packageJson);
            }).ConfigureAwait(false);
        }

        return new CollectedDependencies(dependencies, problems, graphs);
    }

    private static readonly string[] ProjectExtensions = [".csproj", ".fsproj", ".vbproj"];

    private static bool IsProjectFile(string path) =>
        ProjectExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    private static async Task ParseAsync(
        string relativePath,
        List<string> problems,
        List<Dependency> dependencies,
        Dictionary<string, DependencyGraph> graphs,
        Func<Task<ParsedLockfile>> parse)
    {
        try
        {
            var lockfile = await parse().ConfigureAwait(false);
            dependencies.AddRange(lockfile.Dependencies);
            graphs[relativePath] = lockfile.Graph;
        }
        catch (LockfileFormatException ex)
        {
            problems.Add(ex.Message);
        }
        catch (IOException ex)
        {
            problems.Add($"{relativePath}: {ex.Message}");
        }
    }
}
