using Lydius.Analyzers.Sca.Matching;
using Lydius.Core.Analysis;
using Lydius.Core.Contracts;
using Lydius.Core.Dependencies;
using Lydius.Core.Findings;

namespace Lydius.Analyzers.Sca;

/// <summary>Outcome of an SCA run.</summary>
public sealed record ScaResult(
    IReadOnlyList<Dependency> Dependencies,
    IReadOnlyList<Finding> Findings,
    IReadOnlyList<string> Problems);

/// <summary>Finds vulnerable dependencies: parses lockfiles, then asks an <see cref="IAdvisorySource"/> about them.</summary>
public sealed class ScaAnalyzer(IAdvisorySource advisories) : IAnalyzer
{
    public string Id => "sca";

    public async Task<IReadOnlyList<Finding>> AnalyzeAsync(Workspace workspace, AnalyzerOptions options, CancellationToken ct) =>
        (await ScanAsync(workspace, options, ct).ConfigureAwait(false)).Findings;

    public async Task<ScaResult> ScanAsync(Workspace workspace, AnalyzerOptions options, CancellationToken ct)
    {
        var collection = await DependencyCollector.CollectAsync(workspace, options, ct).ConfigureAwait(false);
        if (collection.Dependencies.Count == 0)
        {
            return new ScaResult([], [], collection.Problems);
        }

        var queries = collection.Dependencies
            .Select(d => new PackageVersion(d.Ecosystem, d.Ecosystem.NormalizePackageName(d.Name), d.Version))
            .Distinct()
            .ToList();
        var matches = await advisories.QueryAsync(queries, ct).ConfigureAwait(false);
        var findings = BuildFindings(collection.Dependencies, collection.Graphs, matches);

        return new ScaResult(collection.Dependencies, findings, collection.Problems);
    }

    /// <summary>Builds one finding per (lockfile, package, advisory) from matched advisories and dependency graphs.</summary>
    public static IReadOnlyList<Finding> BuildFindings(
        IReadOnlyList<Dependency> dependencies,
        IReadOnlyDictionary<string, DependencyGraph> graphs,
        IReadOnlyList<AdvisoryMatch> matches)
    {
        var matchesByPackage = matches.ToLookup(m =>
            new PackageVersion(m.Package.Ecosystem, m.Package.Ecosystem.NormalizePackageName(m.Package.Name), m.Package.Version));

        // One finding per (lockfile, package, advisory). A lockfile can hold several versions of a
        // package; they share the fingerprint, so they are reported together.
        return [.. dependencies
            .GroupBy(d => (d.ManifestPath, d.Ecosystem, Name: d.Ecosystem.NormalizePackageName(d.Name)))
            .SelectMany(group => group
                .SelectMany(d => matchesByPackage[new PackageVersion(d.Ecosystem, group.Key.Name, d.Version)].Select(m => (Dependency: d, Match: m)))
                .GroupBy(x => x.Match.AdvisoryId, StringComparer.Ordinal)
                .Select(byAdvisory =>
                {
                    List<Dependency> installs = [.. byAdvisory.Select(x => x.Dependency)];
                    var graph = graphs.GetValueOrDefault(group.Key.ManifestPath) ?? DependencyGraph.Empty;
                    return CreateFinding(installs, MergeFixedVersions(byAdvisory.Select(x => x.Match).ToList())) with
                    {
                        DependencyPaths = graph.FindPaths(group.Key.Ecosystem, group.Key.Name, installs.Select(d => d.Version)),
                    };
                }))
            .OrderByDescending(f => f.Severity)
            .ThenBy(f => f.Location.FilePath, StringComparer.Ordinal)
            .ThenBy(f => f.RuleId, StringComparer.Ordinal)];
    }

    /// <summary>Combines the fix versions reported for each installed version of the same package.</summary>
    private static AdvisoryMatch MergeFixedVersions(List<AdvisoryMatch> matches) =>
        matches[0] with
        {
            FixedVersions = AffectedVersionMatcher.OrderVersions(matches[0].Package.Ecosystem, matches.SelectMany(m => m.FixedVersions)),
        };

    /// <param name="dependencies">Installs of the same package in the same lockfile (usually one).</param>
    internal static Finding CreateFinding(IReadOnlyList<Dependency> dependencies, AdvisoryMatch match)
    {
        var dependency = dependencies[0];
        var versions = dependencies.Select(d => d.Version).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.Ordinal);
        var aliases = match.Aliases.Count > 0 ? $" ({string.Join(", ", match.Aliases)})" : string.Empty;
        var summary = string.IsNullOrWhiteSpace(match.Summary) ? string.Empty : $": {match.Summary.Trim()}";
        var remedy = match.FixedVersions.Count > 0
            ? $" Fixed in {string.Join(", ", match.FixedVersions)}."
            : " No fixed version is available.";

        return new Finding
        {
            RuleId = match.AdvisoryId,
            Kind = FindingKind.Sca,
            Severity = match.Severity,
            Message = ScaFindingMessage.Format(dependency.Name, versions, $"{match.AdvisoryId}{aliases}{summary}.{remedy}"),
            Location = new SourceLocation(dependency.ManifestPath),

            // Identity is advisory + lockfile + package. The version is left out on purpose: bumping to
            // another still-vulnerable version is the same issue, not a fixed one plus a new one.
            Fingerprint = Fingerprint.Compute(
                match.AdvisoryId,
                dependency.ManifestPath,
                $"{dependency.Ecosystem.ToOsvName()}:{dependency.Ecosystem.NormalizePackageName(dependency.Name)}",
                snippet: null),
            HelpUri = new Uri($"https://osv.dev/vulnerability/{Uri.EscapeDataString(match.AdvisoryId)}"),
        };
    }
}
