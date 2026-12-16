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
/// is read from the <c>obj/project.assets.json</c> a restore leaves next to it, under the project file's path. A Maven
/// project is read from the <c>dependency-tree.txt</c> that <c>mvn dependency:tree</c> wrote next to its
/// <c>pom.xml</c> (or in <c>target/</c>), else from the <c>pom.xml</c> itself, under the POM's path; a Gradle project
/// from its <c>gradle.lockfile</c> (ADR 0073).
/// </summary>
public static class DependencyCollector
{
    public static async Task<CollectedDependencies> CollectAsync(Workspace workspace, AnalyzerOptions options, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        var collected = new Collected();
        await CollectNuGetAsync(workspace, options, collected, ct).ConfigureAwait(false);
        await CollectNpmAsync(workspace, options, collected, ct).ConfigureAwait(false);
        await CollectMavenAsync(workspace, options, collected, ct).ConfigureAwait(false);
        await CollectGradleAsync(workspace, options, collected, ct).ConfigureAwait(false);
        return new CollectedDependencies(collected.Dependencies, collected.Problems, collected.Graphs);
    }

    private static async Task CollectNuGetAsync(Workspace workspace, AnalyzerOptions options, Collected collected, CancellationToken ct)
    {
        foreach (var path in workspace.FindFiles(NuGetLockfileParser.FileName, options))
        {
            var relative = workspace.GetRelativePath(path);
            await collected.ParseAsync(relative, async () =>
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
            await collected.ParseAsync(relative, async () =>
                NuGetAssetsFileParser.Read(await File.ReadAllTextAsync(assets, ct).ConfigureAwait(false), relative)).ConfigureAwait(false);
        }
    }

    private static async Task CollectNpmAsync(Workspace workspace, AnalyzerOptions options, Collected collected, CancellationToken ct)
    {
        foreach (var path in workspace.FindFiles(NpmLockfileParser.FileName, options))
        {
            var relative = workspace.GetRelativePath(path);
            var packageJsonPath = Path.Combine(Path.GetDirectoryName(path)!, "package.json");
            await collected.ParseAsync(relative, async () =>
            {
                var lockfile = await File.ReadAllTextAsync(path, ct).ConfigureAwait(false);
                var packageJson = File.Exists(packageJsonPath)
                    ? await File.ReadAllTextAsync(packageJsonPath, ct).ConfigureAwait(false)
                    : null;
                return NpmLockfileParser.Read(lockfile, relative, packageJson);
            }).ConfigureAwait(false);
        }
    }

    private static async Task CollectMavenAsync(Workspace workspace, AnalyzerOptions options, Collected collected, CancellationToken ct)
    {
        foreach (var pom in workspace.FindFiles(MavenPomParser.FileName, options))
        {
            var relative = workspace.GetRelativePath(pom);
            var directory = Path.GetDirectoryName(pom)!;
            var tree = new[] { Path.Combine(directory, MavenDependencyTreeParser.FileName), Path.Combine(directory, "target", MavenDependencyTreeParser.FileName) }
                .FirstOrDefault(File.Exists);
            await collected.ParseAsync(relative, async () => tree is not null
                ? MavenDependencyTreeParser.Read(await File.ReadAllTextAsync(tree, ct).ConfigureAwait(false), relative)
                : MavenPomParser.Read(await File.ReadAllTextAsync(pom, ct).ConfigureAwait(false), relative, pom, path => ReadInside(workspace, path))).ConfigureAwait(false);
        }
    }

    private static async Task CollectGradleAsync(Workspace workspace, AnalyzerOptions options, Collected collected, CancellationToken ct)
    {
        foreach (var path in workspace.FindFiles(GradleLockfileParser.FileName, options))
        {
            var relative = workspace.GetRelativePath(path);
            var buildScript = GradleLockfileParser.BuildScripts
                .Select(name => Path.Combine(Path.GetDirectoryName(path)!, name))
                .FirstOrDefault(File.Exists);
            await collected.ParseAsync(relative, async () => GradleLockfileParser.Read(
                await File.ReadAllTextAsync(path, ct).ConfigureAwait(false),
                relative,
                buildScript is null ? null : await File.ReadAllTextAsync(buildScript, ct).ConfigureAwait(false))).ConfigureAwait(false);
        }
    }

    /// <summary>A parent POM's text, or null when there is none at that path or it is outside the workspace.</summary>
    private static string? ReadInside(Workspace workspace, string path)
    {
        var root = Path.GetFullPath(workspace.RootPath).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        return Path.GetFullPath(path).StartsWith(root, StringComparison.Ordinal) && File.Exists(path) ? File.ReadAllText(path) : null;
    }

    private static readonly string[] ProjectExtensions = [".csproj", ".fsproj", ".vbproj"];

    private static bool IsProjectFile(string path) =>
        ProjectExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    /// <summary>What the lockfiles found so far, and the problems reading them.</summary>
    private sealed class Collected
    {
        public List<Dependency> Dependencies { get; } = [];

        public List<string> Problems { get; } = [];

        public Dictionary<string, DependencyGraph> Graphs { get; } = new(StringComparer.Ordinal);

        public async Task ParseAsync(string relativePath, Func<Task<ParsedLockfile>> parse)
        {
            try
            {
                var lockfile = await parse().ConfigureAwait(false);
                Dependencies.AddRange(lockfile.Dependencies);
                Graphs[relativePath] = lockfile.Graph;
            }
            catch (LockfileFormatException ex)
            {
                Problems.Add(ex.Message);
            }
            catch (IOException ex)
            {
                Problems.Add($"{relativePath}: {ex.Message}");
            }
        }
    }
}
