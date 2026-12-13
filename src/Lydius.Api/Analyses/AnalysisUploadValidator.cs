using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using Lydius.Core.Contracts;
using Lydius.Core.Dependencies;
using Lydius.Core.Findings;

namespace Lydius.Api.Analyses;

internal static partial class AnalysisUploadValidator
{
    private const int MaxErrors = 20;

    /// <returns>Validation errors by field; empty when the upload is valid.</returns>
    public static Dictionary<string, string[]> Validate(AnalysisUploadRequest request)
    {
        var errors = new Errors();
        if (!IsBranchName(request.Branch))
        {
            errors.Add("branch", "A branch name of 1 to 255 characters is required.");
        }

        if (request.CommitSha is null || !CommitSha().IsMatch(request.CommitSha.Trim()))
        {
            errors.Add("commitSha", "A commit SHA of 7 to 64 hex characters is required.");
        }

        if (request.MergeRequest is { } mergeRequest)
        {
            ValidateMergeRequest(mergeRequest, request.Branch, errors);
        }

        var findings = request.Findings ?? [];
        var dependencies = request.Dependencies ?? [];
        if (findings.Count > AnalysisUploadRequest.MaxFindings)
        {
            errors.Add("findings", $"At most {AnalysisUploadRequest.MaxFindings} findings per analysis.");
        }

        if (dependencies.Count > AnalysisUploadRequest.MaxDependencies)
        {
            errors.Add("dependencies", $"At most {AnalysisUploadRequest.MaxDependencies} dependencies per analysis.");
        }

        for (var i = 0; i < findings.Count; i++)
        {
            ValidateFinding(findings[i], $"findings[{i}]", errors);
        }

        for (var i = 0; i < dependencies.Count; i++)
        {
            ValidateDependency(dependencies[i], $"dependencies[{i}]", errors);
        }

        if (request.Coverage is { } coverage)
        {
            ValidateCoverage(coverage, errors);
        }

        if (request.ArchitectureMetrics is { } arch)
        {
            ValidateArchitectureMetrics(arch, errors);
        }

        return errors.ToDictionary();
    }

    private static void ValidateMergeRequest(MergeRequestRef mergeRequest, string? branch, Errors errors)
    {
        if (string.IsNullOrWhiteSpace(mergeRequest.Id) || mergeRequest.Id.Trim().Length > MergeRequestRef.MaxIdLength || mergeRequest.Id.Any(char.IsControl))
        {
            errors.Add("mergeRequest.id", $"1 to {MergeRequestRef.MaxIdLength} characters.");
        }

        if (!IsBranchName(mergeRequest.TargetBranch))
        {
            errors.Add("mergeRequest.targetBranch", "A branch name of 1 to 255 characters is required.");
        }
        else if (!string.IsNullOrWhiteSpace(branch) && string.Equals(mergeRequest.TargetBranch.Trim(), branch.Trim(), StringComparison.Ordinal))
        {
            errors.Add("mergeRequest.targetBranch", "Must differ from the scanned branch.");
        }

        if (!string.IsNullOrWhiteSpace(mergeRequest.Title)
            && (mergeRequest.Title.Trim().Length > MergeRequestRef.MaxTitleLength || mergeRequest.Title.Any(char.IsControl)))
        {
            errors.Add("mergeRequest.title", $"At most {MergeRequestRef.MaxTitleLength} characters, without control characters.");
        }

        if (!string.IsNullOrWhiteSpace(mergeRequest.Url) && !IsMergeRequestUrl(mergeRequest.Url.Trim()))
        {
            errors.Add("mergeRequest.url", $"Must be an absolute http(s) URL of at most {MergeRequestRef.MaxUrlLength} characters.");
        }
    }

    private static bool IsMergeRequestUrl(string url) =>
        url.Length <= MergeRequestRef.MaxUrlLength
        && Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && uri.Scheme is "http" or "https";

    /// <summary>The finding's own fields, then what it may carry (lines, snippet, dependency paths, complexity, help link).</summary>
    private static void ValidateFinding(UploadedFinding? f, string field, Errors errors)
    {
        if (f is null)
        {
            errors.Add(field, "Must not be null.");
            return;
        }

        if (string.IsNullOrWhiteSpace(f.RuleId) || f.RuleId.Length > 200)
        {
            errors.Add($"{field}.ruleId", "1 to 200 characters.");
        }

        if (string.IsNullOrWhiteSpace(f.FilePath) || f.FilePath.Length > 1000)
        {
            errors.Add($"{field}.filePath", "1 to 1000 characters.");
        }

        if (string.IsNullOrWhiteSpace(f.Message))
        {
            errors.Add($"{field}.message", "Required.");
        }

        if (f.Fingerprint is not { Length: 64 } || !f.Fingerprint.All(Uri.IsHexDigit))
        {
            errors.Add($"{field}.fingerprint", "A 64-character hex fingerprint is required.");
        }

        if (!Enum.IsDefined(f.Severity) || !Enum.IsDefined(f.Kind))
        {
            errors.Add(field, "Unknown severity or kind.");
        }

        ValidateLocation(f, field, errors);
        ValidateAttachments(f, field, errors);
    }

    private static void ValidateLocation(UploadedFinding f, string field, Errors errors)
    {
        if (f.Line is < 1)
        {
            errors.Add($"{field}.line", "Lines are 1-based.");
        }

        if (f.EndLine is { } endLine && (f.Line is null || endLine < f.Line))
        {
            errors.Add($"{field}.endLine", "Needs a line, and must not come before it.");
        }

        if (f.Snippet is { } snippet && (snippet.StartLine < 1 || snippet.Text is null || snippet.Text.Length > CodeSnippet.MaxLength))
        {
            errors.Add($"{field}.snippet", $"A 1-based start line and at most {CodeSnippet.MaxLength} characters of text.");
        }
    }

    private static void ValidateAttachments(UploadedFinding f, string field, Errors errors)
    {
        if (f.DependencyPaths is { } paths && !ValidPaths(paths))
        {
            errors.Add(
                $"{field}.dependencyPaths",
                $"At most {PackageRef.MaxPathsPerFinding} paths of 1 to {PackageRef.MaxPathLength} packages, each with a name (≤300) and an optional version (≤200).");
        }

        if (f.Complexity is { } complexity && !ValidComplexity(complexity))
        {
            errors.Add(
                $"{field}.complexity",
                $"Complexity ≥ 1, maximum ≥ 0, base 0 or 1, and at most {ComplexityBreakdown.MaxPoints} points with a kind (≤{ComplexityBreakdown.MaxKindLength}), 1-based line and weight ≥ 1.");
        }

        if (f.HelpUri is { } uri && (!uri.IsAbsoluteUri || uri.Scheme is not ("http" or "https") || uri.AbsoluteUri.Length > 2000))
        {
            errors.Add($"{field}.helpUri", "Must be an absolute http(s) URL.");
        }
    }

    private static void ValidateDependency(UploadedDependency? d, string field, Errors errors)
    {
        if (d is null || !IsPackage(d.Name, d.Version) || string.IsNullOrWhiteSpace(d.ManifestPath) || d.ManifestPath.Length > 1000)
        {
            errors.Add(field, "Name (≤300), version (≤200) and manifest path (≤1000) are required.");
        }
        else if (d.DependsOn is { } children
            && (children.Count > UploadedDependency.MaxDependsOn || children.Any(c => c is null || !IsPackage(c.Name, c.Version))))
        {
            errors.Add($"{field}.dependsOn", $"At most {UploadedDependency.MaxDependsOn} packages, each with a name (≤300) and a version (≤200).");
        }
    }

    /// <summary>Files with unique paths, each line sorted, unique, 1-based, with sane counts (ADR 0051).</summary>
    private static void ValidateCoverage(UploadedCoverage coverage, Errors errors)
    {
        if (coverage.ChangesSince is { } since && !CommitSha().IsMatch(since.Trim()))
        {
            errors.Add("coverage.changesSince", "A commit SHA of 7 to 64 hex characters.");
        }

        var files = coverage.Files ?? [];
        if (files.Count > UploadedCoverage.MaxFiles)
        {
            errors.Add("coverage.files", $"At most {UploadedCoverage.MaxFiles} files.");
            return;
        }

        var paths = new HashSet<string>(StringComparer.Ordinal);
        long lines = 0;
        for (var i = 0; i < files.Count; i++)
        {
            lines += ValidateCoverageFile(files[i], $"coverage.files[{i}]", paths, errors);
        }

        if (lines > UploadedCoverage.MaxLines)
        {
            errors.Add("coverage.files", $"At most {UploadedCoverage.MaxLines} coverable lines in all.");
        }
    }

    /// <summary>Checks one file of coverage; returns its number of lines.</summary>
    private static int ValidateCoverageFile(UploadedFileCoverage? file, string field, HashSet<string> paths, Errors errors)
    {
        if (file is null)
        {
            errors.Add(field, "Must not be null.");
            return 0;
        }

        if (string.IsNullOrWhiteSpace(file.Path) || file.Path.Length > UploadedCoverage.MaxPathLength || file.Path.Any(char.IsControl))
        {
            errors.Add($"{field}.path", $"1 to {UploadedCoverage.MaxPathLength} characters.");
        }
        else if (!paths.Add(file.Path))
        {
            errors.Add($"{field}.path", "Listed twice.");
        }

        if (file.Lines is null || !ValidCoverageLines(file.Lines))
        {
            errors.Add($"{field}.lines", "Sorted, unique [line, hits] or [line, hits, branches, coveredBranches], 1-based, no negative counts, covered branches ≤ branches.");
        }

        if (file.ChangedLines is { } changed && !changed.All(l => l >= 1))
        {
            errors.Add($"{field}.changedLines", "Lines are 1-based.");
        }

        return file.Lines?.Count ?? 0;
    }

    private static bool ValidCoverageLines(IReadOnlyList<int[]> lines)
    {
        var previous = 0;
        foreach (var line in lines)
        {
            if (line is null || line.Length is not (2 or 4) || line[0] <= previous || line[1] < 0
                || line.Length == 4 && (line[2] < 0 || line[3] < 0 || line[3] > line[2]))
            {
                return false;
            }

            previous = line[0];
        }

        return true;
    }

    private static bool IsPackage(string? name, string? version) =>
        !string.IsNullOrWhiteSpace(name) && name.Length <= 300 && !string.IsNullOrWhiteSpace(version) && version.Length <= 200;

    private static bool IsBranchName([NotNullWhen(true)] string? branch) =>
        !string.IsNullOrWhiteSpace(branch) && branch.Trim().Length <= 255 && !branch.Any(char.IsControl);

    private static bool ValidPaths(IReadOnlyList<IReadOnlyList<PackageRef>> paths) =>
        paths.Count <= PackageRef.MaxPathsPerFinding
        && paths.All(path => path is { Count: > 0 and <= PackageRef.MaxPathLength }
            && path.All(p => p is { Name: { Length: > 0 and <= 300 } name } && !string.IsNullOrWhiteSpace(name) && p.Version is null or { Length: > 0 and <= 200 }));

    private static bool ValidComplexity(ComplexityBreakdown complexity) =>
        complexity.Complexity >= 1
        && complexity.Maximum >= 0
        && complexity.Base is >= 0 and <= 1
        && (complexity.Calculation is null || (complexity.Calculation.Length <= ComplexityBreakdown.MaxKindLength && !string.IsNullOrWhiteSpace(complexity.Calculation)))
        && complexity.Points is { Count: <= ComplexityBreakdown.MaxPoints } points
        && points.All(p =>
            p is { Kind: { Length: > 0 and <= ComplexityBreakdown.MaxKindLength } kind, Line: >= 1, Column: null or >= 1, Weight: >= 1 }
            && !string.IsNullOrWhiteSpace(kind));

    private static void ValidateArchitectureMetrics(UploadedArchitectureMetrics arch, Errors errors)
    {
        var modules = arch.Modules ?? [];
        var types = arch.Types ?? [];
        ValidateArchitectureCounts(arch, modules.Count, types.Count, errors);
        ValidateArchitectureModules(modules, errors);
        ValidateArchitectureTypes(types, errors);
    }

    private static void ValidateArchitectureCounts(UploadedArchitectureMetrics arch, int moduleCount, int typeCount, Errors errors)
    {
        if (moduleCount > UploadedArchitectureMetrics.MaxModules)
        {
            errors.Add("architectureMetrics.modules", $"At most {UploadedArchitectureMetrics.MaxModules} modules per analysis.");
        }

        if (typeCount > UploadedArchitectureMetrics.MaxTypes)
        {
            errors.Add("architectureMetrics.types", $"At most {UploadedArchitectureMetrics.MaxTypes} types per analysis.");
        }

        if ((arch.ModuleEdges?.Count ?? 0) > UploadedArchitectureMetrics.MaxEdges)
        {
            errors.Add("architectureMetrics.moduleEdges", $"At most {UploadedArchitectureMetrics.MaxEdges} module edges per analysis.");
        }

        if ((arch.TypeEdges?.Count ?? 0) > UploadedArchitectureMetrics.MaxEdges)
        {
            errors.Add("architectureMetrics.typeEdges", $"At most {UploadedArchitectureMetrics.MaxEdges} type edges per analysis.");
        }
    }

    private static void ValidateArchitectureModules(IReadOnlyList<UploadedModuleMetrics> modules, Errors errors)
    {
        for (var i = 0; i < modules.Count; i++)
        {
            var m = modules[i];
            if (string.IsNullOrWhiteSpace(m.Name) || m.Name.Length > UploadedArchitectureMetrics.MaxNameLength)
            {
                errors.Add($"architectureMetrics.modules[{i}].name", $"Module name must be 1 to {UploadedArchitectureMetrics.MaxNameLength} characters.");
                break;
            }
        }
    }

    private static void ValidateArchitectureTypes(IReadOnlyList<UploadedTypeMetrics> types, Errors errors)
    {
        for (var i = 0; i < types.Count; i++)
        {
            var t = types[i];
            if (string.IsNullOrWhiteSpace(t.Name) || t.Name.Length > UploadedArchitectureMetrics.MaxNameLength)
            {
                errors.Add($"architectureMetrics.types[{i}].name", $"Type name must be 1 to {UploadedArchitectureMetrics.MaxNameLength} characters.");
                break;
            }

            if (string.IsNullOrWhiteSpace(t.FilePath) || t.FilePath.Length > UploadedArchitectureMetrics.MaxPathLength)
            {
                errors.Add($"architectureMetrics.types[{i}].filePath", $"File path must be 1 to {UploadedArchitectureMetrics.MaxPathLength} characters.");
                break;
            }
        }
    }

    /// <summary>Errors by field, at most <see cref="MaxErrors"/> in all.</summary>
    private sealed class Errors
    {
        private readonly Dictionary<string, List<string>> byField = [];
        private int count;

        public void Add(string field, string message)
        {
            if (count >= MaxErrors)
            {
                return;
            }

            count++;
            if (!byField.TryGetValue(field, out var list))
            {
                byField[field] = list = [];
            }

            list.Add(message);
        }

        public Dictionary<string, string[]> ToDictionary() => byField.ToDictionary(e => e.Key, e => e.Value.ToArray());
    }

    [GeneratedRegex("^[0-9a-fA-F]{7,64}$")]
    private static partial Regex CommitSha();
}
