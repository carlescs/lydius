using Lydius.Core.Analysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.MSBuild;
using AnalyzerOptions = Lydius.Core.Analysis.AnalyzerOptions;
using Workspace = Lydius.Core.Analysis.Workspace;

namespace Lydius.Analyzers.CSharp.Loading;

/// <summary>
/// Finds and loads the workspace's C# code. With <c>--solution</c>, that solution or project; otherwise
/// the solutions at the workspace root, or, if there are none, every project. Each source file is
/// analyzed once (the first project that compiles it wins), and only files the workspace walk keeps
/// (not git-ignored, not excluded, so not <c>obj/</c>).
/// </summary>
internal static class ProjectLoader
{
    private const int MaxReportedProblems = 5;

    public static async Task<LoadResult> LoadAsync(Workspace workspace, AnalyzerOptions options, string? solutionPath, CancellationToken ct)
    {
        var files = workspace.EnumerateFiles(options);
        var sources = files
            .Where(f => f.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) && !IsGeneratedFileName(f))
            .ToHashSet(StringComparer.Ordinal);
        if (sources.Count == 0)
        {
            return new LoadResult(LoadMode.None, [], 0, []);
        }

        var problems = new List<string>();
        List<string> entryPoints;
        if (solutionPath is not null)
        {
            var full = Path.GetFullPath(solutionPath, workspace.RootPath);
            if (!File.Exists(full))
            {
                problems.Add($"--solution {solutionPath}: file not found; analyzing C# files without project information.");
                return SourceOnly(sources, problems, ct);
            }

            entryPoints = [full];
        }
        else
        {
            var solutions = Directory.EnumerateFiles(workspace.RootPath)
                .Where(f => f.EndsWith(".sln", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase))
                .Order(StringComparer.Ordinal)
                .ToList();
            entryPoints = solutions.Count > 0
                ? solutions
                : [.. files.Where(f => f.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))];
        }

        if (entryPoints.Count == 0)
        {
            return SourceOnly(sources, problems, ct);
        }

        try
        {
            return await LoadWithMSBuildAsync(workspace, entryPoints, sources, problems, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            problems.Add($"MSBuild could not load the C# projects ({ex.GetType().Name}: {FirstLine(ex.Message)}); analyzing the files without project information.");
            return SourceOnly(sources, problems, ct);
        }
    }

    /// <summary>The C# projects of the solutions and projects in <paramref name="entryPoints"/>, each once.</summary>
    private static async Task<Dictionary<ProjectId, Project>> OpenProjectsAsync(
        MSBuildWorkspace msbuild, IReadOnlyList<string> entryPoints, CancellationToken ct)
    {
        var projects = new Dictionary<ProjectId, Project>();
        foreach (var entry in entryPoints)
        {
            var solution = entry.EndsWith("proj", StringComparison.OrdinalIgnoreCase)
                ? (await msbuild.OpenProjectAsync(entry, cancellationToken: ct)).Solution
                : await msbuild.OpenSolutionAsync(entry, cancellationToken: ct);
            // A project MSBuild failed to evaluate still comes back, with no documents: treat it as not loaded.
            foreach (var project in solution.Projects.Where(p => p.Language == LanguageNames.CSharp && p.DocumentIds.Count > 0))
            {
                projects.TryAdd(project.Id, project);
            }
        }

        return projects;
    }

    private static async Task<LoadResult> LoadWithMSBuildAsync(
        Workspace workspace, IReadOnlyList<string> entryPoints, HashSet<string> sources, List<string> problems, CancellationToken ct)
    {
        using var msbuild = MSBuildWorkspace.Create();
        var failures = 0;
        msbuild.RegisterWorkspaceFailedHandler(e =>
        {
            if (e.Diagnostic.Kind == WorkspaceDiagnosticKind.Failure && failures++ < MaxReportedProblems)
            {
                problems.Add($"MSBuild: {FirstLine(e.Diagnostic.Message)}");
            }
        });

        var projects = await OpenProjectsAsync(msbuild, entryPoints, ct);
        if (projects.Count == 0)
        {
            problems.Add("MSBuild loaded no C# project; analyzing the files without project information.");
            return SourceOnly(sources, problems, ct);
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        var units = new List<AnalysisUnit>();
        var brokenGenerators = new HashSet<string>(StringComparer.Ordinal);
        foreach (var project in projects.Values.OrderBy(p => p.FilePath, StringComparer.Ordinal))
        {
            ct.ThrowIfCancellationRequested();
            var isComplete = CheckComplete(workspace, project, brokenGenerators, problems);
            var compilation = await project.GetCompilationAsync(ct);
            if (compilation is null)
            {
                continue;
            }

            var trees = compilation.SyntaxTrees
                .Where(t => sources.Contains(t.FilePath) && seen.Add(t.FilePath))
                .ToList();
            if (trees.Count > 0)
            {
                units.Add(new AnalysisUnit(compilation, trees, isComplete));
            }
        }

        AddOrphans(workspace, sources, seen, projects.Values, units, problems, ct);
        return new LoadResult(LoadMode.MSBuild, units, projects.Count, problems);
    }

    /// <summary>Whether a project loaded with everything its build has; if not, <paramref name="problems"/> says why.</summary>
    private static bool CheckComplete(Workspace workspace, Project project, HashSet<string> brokenGenerators, List<string> problems)
    {
        if (project.FilePath is { } projectFile && !IsRestored(projectFile))
        {
            problems.Add($"{workspace.GetRelativePath(projectFile)} is not restored: types from its NuGet packages are matched by name only. Run `dotnet restore` before `lydius scan`.");
            return false;
        }

        if (WhyIncomplete(project, brokenGenerators) is { } reason)
        {
            problems.Add($"{project.Name}: {reason}, so compiler errors and warnings are not reported for it.");
            return false;
        }

        return true;
    }

    /// <summary>
    /// What a restored project lacks here that its build has, null when nothing: without it the compiler would report
    /// errors the build does not have.
    /// </summary>
    /// <param name="brokenGenerators">Paths of the generator assemblies that could not be loaded so far; projects share them.</param>
    private static string? WhyIncomplete(Project project, HashSet<string> brokenGenerators)
    {
        if (project.AllProjectReferences.Any(r => project.Solution.GetProject(r.ProjectId) is not { DocumentIds.Count: > 0 }))
        {
            return "a project it references could not be loaded";
        }

        foreach (var reference in project.AnalyzerReferences.OfType<AnalyzerFileReference>())
        {
            void OnFailed(object? sender, AnalyzerLoadFailureEventArgs e)
            {
                if (e.ErrorCode != AnalyzerLoadFailureEventArgs.FailureErrorCode.NoAnalyzers)
                {
                    brokenGenerators.Add(reference.FullPath);
                }
            }

            // A reference says only once, the first time it is asked, that it could not be loaded.
            reference.AnalyzerLoadFailed += OnFailed;
            reference.GetGenerators(LanguageNames.CSharp);
            reference.AnalyzerLoadFailed -= OnFailed;
            if (brokenGenerators.Contains(reference.FullPath))
            {
                return $"the source generators in {Path.GetFileName(reference.FullPath)} could not be loaded";
            }
        }

        return null;
    }

    /// <summary>
    /// Files outside every loaded project's directory (a project that failed to load, a project the solution doesn't
    /// list, loose scripts) are analyzed without project information rather than skipped. Files inside a project's
    /// directory that it doesn't compile were excluded on purpose.
    /// </summary>
    private static void AddOrphans(
        Workspace workspace, HashSet<string> sources, HashSet<string> seen, IEnumerable<Project> projects, List<AnalysisUnit> units, List<string> problems, CancellationToken ct)
    {
        var projectDirectories = projects
            .Select(p => p.FilePath is { } f ? Path.GetDirectoryName(f) + Path.DirectorySeparatorChar : null)
            .OfType<string>()
            .ToList();
        var orphans = sources
            .Where(s => !seen.Contains(s) && !projectDirectories.Any(d => s.StartsWith(d, StringComparison.Ordinal)))
            .Order(StringComparer.Ordinal)
            .ToList();
        if (orphans.Count > 0)
        {
            units.Add(SourceOnlyCompilation.Create(orphans.Select(p => (p, File.ReadAllText(p))), ct));
            problems.Add($"{orphans.Count} C# file(s) belong to no loaded project, for example {workspace.GetRelativePath(orphans[0])}; analyzed without project information.");
        }
    }

    private static LoadResult SourceOnly(HashSet<string> sources, List<string> problems, CancellationToken ct)
    {
        var unit = SourceOnlyCompilation.Create(sources.Order(StringComparer.Ordinal).Select(p => (p, File.ReadAllText(p))), ct);
        return new LoadResult(LoadMode.SourceOnly, [unit], 0, problems);
    }

    /// <summary>A project is restored when NuGet wrote its assets file (default location).</summary>
    private static bool IsRestored(string projectFile) =>
        File.Exists(Path.Combine(Path.GetDirectoryName(projectFile)!, "obj", "project.assets.json"));

    internal static bool IsGeneratedFileName(string path) =>
        path.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase)
        || path.EndsWith(".g.i.cs", StringComparison.OrdinalIgnoreCase)
        || path.EndsWith(".designer.cs", StringComparison.OrdinalIgnoreCase)
        || path.EndsWith(".generated.cs", StringComparison.OrdinalIgnoreCase);

    private static string FirstLine(string message)
    {
        var line = message.Split('\n')[0].Trim();
        return line.Length > 200 ? line[..200] + "…" : line;
    }
}
