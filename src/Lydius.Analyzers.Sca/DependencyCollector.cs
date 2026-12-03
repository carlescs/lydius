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

/// <summary>Discovers lockfiles in a workspace and parses them.</summary>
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
