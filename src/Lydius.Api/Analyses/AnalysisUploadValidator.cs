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
        var errors = new Dictionary<string, List<string>>();
        void Add(string field, string message)
        {
            if (errors.Values.Sum(e => e.Count) < MaxErrors)
            {
                (errors.TryGetValue(field, out var list) ? list : errors[field] = []).Add(message);
            }
        }

        if (string.IsNullOrWhiteSpace(request.Branch) || request.Branch.Trim().Length > 255 || request.Branch.Any(char.IsControl))
        {
            Add("branch", "A branch name of 1 to 255 characters is required.");
        }

        if (request.CommitSha is null || !CommitSha().IsMatch(request.CommitSha.Trim()))
        {
            Add("commitSha", "A commit SHA of 7 to 64 hex characters is required.");
        }

        if (request.MergeRequest is { } mergeRequest)
        {
            if (string.IsNullOrWhiteSpace(mergeRequest.Id) || mergeRequest.Id.Trim().Length > MergeRequestRef.MaxIdLength || mergeRequest.Id.Any(char.IsControl))
            {
                Add("mergeRequest.id", $"1 to {MergeRequestRef.MaxIdLength} characters.");
            }

            if (string.IsNullOrWhiteSpace(mergeRequest.TargetBranch) || mergeRequest.TargetBranch.Trim().Length > 255 || mergeRequest.TargetBranch.Any(char.IsControl))
            {
                Add("mergeRequest.targetBranch", "A branch name of 1 to 255 characters is required.");
            }
            else if (!string.IsNullOrWhiteSpace(request.Branch) && string.Equals(mergeRequest.TargetBranch.Trim(), request.Branch.Trim(), StringComparison.Ordinal))
            {
                Add("mergeRequest.targetBranch", "Must differ from the scanned branch.");
            }

            if (mergeRequest.Title is not null && !string.IsNullOrWhiteSpace(mergeRequest.Title)
                && (mergeRequest.Title.Trim().Length > MergeRequestRef.MaxTitleLength || mergeRequest.Title.Any(char.IsControl)))
            {
                Add("mergeRequest.title", $"At most {MergeRequestRef.MaxTitleLength} characters, without control characters.");
            }

            if (mergeRequest.Url is not null && !string.IsNullOrWhiteSpace(mergeRequest.Url))
            {
                var trimmedUrl = mergeRequest.Url.Trim();
                if (trimmedUrl.Length > MergeRequestRef.MaxUrlLength
                    || !Uri.TryCreate(trimmedUrl, UriKind.Absolute, out var mrUri)
                    || mrUri.Scheme is not ("http" or "https"))
                {
                    Add("mergeRequest.url", $"Must be an absolute http(s) URL of at most {MergeRequestRef.MaxUrlLength} characters.");
                }
            }
        }

        var findings = request.Findings ?? [];
        var dependencies = request.Dependencies ?? [];
        if (findings.Count > AnalysisUploadRequest.MaxFindings)
        {
            Add("findings", $"At most {AnalysisUploadRequest.MaxFindings} findings per analysis.");
        }

        if (dependencies.Count > AnalysisUploadRequest.MaxDependencies)
        {
            Add("dependencies", $"At most {AnalysisUploadRequest.MaxDependencies} dependencies per analysis.");
        }

        for (var i = 0; i < findings.Count; i++)
        {
            var f = findings[i];
            if (f is null)
            {
                Add($"findings[{i}]", "Must not be null.");
                continue;
            }

            if (string.IsNullOrWhiteSpace(f.RuleId) || f.RuleId.Length > 200)
            {
                Add($"findings[{i}].ruleId", "1 to 200 characters.");
            }

            if (string.IsNullOrWhiteSpace(f.FilePath) || f.FilePath.Length > 1000)
            {
                Add($"findings[{i}].filePath", "1 to 1000 characters.");
            }

            if (string.IsNullOrWhiteSpace(f.Message))
            {
                Add($"findings[{i}].message", "Required.");
            }

            if (f.Fingerprint is not { Length: 64 } || !f.Fingerprint.All(Uri.IsHexDigit))
            {
                Add($"findings[{i}].fingerprint", "A 64-character hex fingerprint is required.");
            }

            if (!Enum.IsDefined(f.Severity) || !Enum.IsDefined(f.Kind))
            {
                Add($"findings[{i}]", "Unknown severity or kind.");
            }

            if (f.Line is < 1)
            {
                Add($"findings[{i}].line", "Lines are 1-based.");
            }

            if (f.EndLine is { } endLine && (f.Line is null || endLine < f.Line))
            {
                Add($"findings[{i}].endLine", "Needs a line, and must not come before it.");
            }

            if (f.Snippet is { } snippet && (snippet.StartLine < 1 || snippet.Text is null || snippet.Text.Length > CodeSnippet.MaxLength))
            {
                Add($"findings[{i}].snippet", $"A 1-based start line and at most {CodeSnippet.MaxLength} characters of text.");
            }

            if (f.DependencyPaths is { } paths && !ValidPaths(paths))
            {
                Add(
                    $"findings[{i}].dependencyPaths",
                    $"At most {PackageRef.MaxPathsPerFinding} paths of 1 to {PackageRef.MaxPathLength} packages, each with a name (≤300) and an optional version (≤200).");
            }

            if (f.Complexity is { } complexity && !ValidComplexity(complexity))
            {
                Add(
                    $"findings[{i}].complexity",
                    $"Complexity ≥ 1, maximum ≥ 0 and at most {ComplexityBreakdown.MaxPoints} decision points with a kind (≤{ComplexityBreakdown.MaxKindLength}) and 1-based line.");
            }

            if (f.HelpUri is { } uri && (!uri.IsAbsoluteUri || uri.Scheme is not ("http" or "https") || uri.AbsoluteUri.Length > 2000))
            {
                Add($"findings[{i}].helpUri", "Must be an absolute http(s) URL.");
            }
        }

        for (var i = 0; i < dependencies.Count; i++)
        {
            var d = dependencies[i];
            if (d is null
                || string.IsNullOrWhiteSpace(d.Name) || d.Name.Length > 300
                || string.IsNullOrWhiteSpace(d.Version) || d.Version.Length > 200
                || string.IsNullOrWhiteSpace(d.ManifestPath) || d.ManifestPath.Length > 1000)
            {
                Add($"dependencies[{i}]", "Name (≤300), version (≤200) and manifest path (≤1000) are required.");
            }
            else if (d.DependsOn is { } children
                && (children.Count > UploadedDependency.MaxDependsOn
                    || children.Any(c => c is null
                        || string.IsNullOrWhiteSpace(c.Name) || c.Name.Length > 300
                        || string.IsNullOrWhiteSpace(c.Version) || c.Version.Length > 200)))
            {
                Add($"dependencies[{i}].dependsOn", $"At most {UploadedDependency.MaxDependsOn} packages, each with a name (≤300) and a version (≤200).");
            }
        }

        return errors.ToDictionary(e => e.Key, e => e.Value.ToArray());
    }

    private static bool ValidPaths(IReadOnlyList<IReadOnlyList<PackageRef>> paths) =>
        paths.Count <= PackageRef.MaxPathsPerFinding
        && paths.All(path => path is { Count: > 0 and <= PackageRef.MaxPathLength }
            && path.All(p => p is { Name: { Length: > 0 and <= 300 } name } && !string.IsNullOrWhiteSpace(name) && p.Version is null or { Length: > 0 and <= 200 }));

    private static bool ValidComplexity(ComplexityBreakdown complexity) =>
        complexity.Complexity >= 1
        && complexity.Maximum >= 0
        && complexity.Points is { Count: <= ComplexityBreakdown.MaxPoints } points
        && points.All(p =>
            p is { Kind: { Length: > 0 and <= ComplexityBreakdown.MaxKindLength } kind, Line: >= 1, Column: null or >= 1 }
            && !string.IsNullOrWhiteSpace(kind));

    [GeneratedRegex("^[0-9a-fA-F]{7,64}$")]
    private static partial Regex CommitSha();
}
