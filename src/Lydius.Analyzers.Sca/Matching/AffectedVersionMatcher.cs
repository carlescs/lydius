using Lydius.Analyzers.Sca.Osv;
using Lydius.Core.Dependencies;
using NuGet.Versioning;

namespace Lydius.Analyzers.Sca.Matching;

/// <summary>Result of checking one package version against one OSV "affected" entry.</summary>
/// <param name="IsAffected">True when the version is vulnerable.</param>
/// <param name="FixedVersions">Fix versions of the range(s) containing the version, lowest first.</param>
public sealed record AffectedResult(bool IsAffected, IReadOnlyList<string> FixedVersions)
{
    public static AffectedResult NotAffected { get; } = new(false, []);
}

/// <summary>
/// Evaluates OSV affected ranges following the OSV schema's algorithm: events are sorted by version,
/// "introduced" opens a vulnerable range, "fixed" closes it at that version, and "last_affected"
/// closes it right after that version. Explicit <c>versions</c> lists are matched exactly.
/// GIT ranges are ignored because they describe commits, not package versions.
/// </summary>
public static class AffectedVersionMatcher
{
    public static AffectedResult Evaluate(Ecosystem ecosystem, OsvAffected affected, string version)
    {
        ArgumentNullException.ThrowIfNull(affected);

        if (!VersionScheme.TryParse(ecosystem, version, out var target))
        {
            // An unparseable installed version can still be listed explicitly.
            return affected.Versions.Contains(version, StringComparer.OrdinalIgnoreCase)
                ? new AffectedResult(true, [])
                : AffectedResult.NotAffected;
        }

        var isAffected = affected.Versions.Any(v =>
            VersionScheme.TryParse(ecosystem, v, out var listed) && VersionScheme.Compare(listed, target) == 0);
        var fixedVersions = new List<SemanticVersion>();

        foreach (var range in affected.Ranges)
        {
            if (range.Type is not ("SEMVER" or "ECOSYSTEM"))
            {
                continue;
            }

            var (inRange, fix) = EvaluateRange(ecosystem, range, target);
            isAffected |= inRange;
            if (inRange && fix is not null)
            {
                fixedVersions.Add(fix);
            }
        }

        if (!isAffected)
        {
            return AffectedResult.NotAffected;
        }

        return new AffectedResult(
            true,
            [.. fixedVersions.Distinct().Order(Comparer<SemanticVersion>.Create(VersionScheme.Compare)).Select(v => v.ToNormalizedString())]);
    }

    /// <summary>Distinct versions in ascending ecosystem order; unparseable ones sort as plain text, last.</summary>
    public static IReadOnlyList<string> OrderVersions(Ecosystem ecosystem, IEnumerable<string> versions) =>
        [.. versions
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(v => (Text: v, Parsed: VersionScheme.TryParse(ecosystem, v, out var parsed) ? parsed : null))
            .OrderBy(v => v.Parsed is null)
            .ThenBy(v => v.Parsed, Comparer<SemanticVersion?>.Create((x, y) => x is null || y is null ? 0 : VersionScheme.Compare(x, y)))
            .ThenBy(v => v.Text, StringComparer.Ordinal)
            .Select(v => v.Text)];

    /// <returns>Whether <paramref name="target"/> is in the range, and the "fixed" version closing it, if any.</returns>
    private static (bool InRange, SemanticVersion? Fix) EvaluateRange(Ecosystem ecosystem, OsvRange range, SemanticVersion target)
    {
        var events = new List<(SemanticVersion? Version, OsvEvent Event)>();
        foreach (var evt in range.Events)
        {
            var raw = evt.Introduced ?? evt.Fixed ?? evt.LastAffected ?? evt.Limit;
            if (evt.Introduced == "0")
            {
                events.Add((null, evt)); // "0" means "since the first version"; sorts first.
            }
            else if (VersionScheme.TryParse(ecosystem, raw, out var parsed))
            {
                events.Add((parsed, evt));
            }
        }

        events.Sort((a, b) => (a.Version, b.Version) switch
        {
            (null, null) => 0,
            (null, _) => -1,
            (_, null) => 1,
            var (x, y) => VersionScheme.Compare(x, y),
        });

        var affected = false;
        SemanticVersion? fix = null;
        foreach (var (eventVersion, evt) in events)
        {
            if (evt.Introduced is not null)
            {
                if (eventVersion is null || VersionScheme.Compare(target, eventVersion) >= 0)
                {
                    affected = true;
                    fix = null;
                }
            }
            else if (evt.Fixed is not null && eventVersion is not null)
            {
                if (VersionScheme.Compare(target, eventVersion) >= 0)
                {
                    affected = false;
                }
                else if (affected && fix is null)
                {
                    fix = eventVersion;
                }
            }
            else if (evt.LastAffected is not null && eventVersion is not null && VersionScheme.Compare(target, eventVersion) > 0)
            {
                affected = false;
            }
            else if (evt.Limit is not null && eventVersion is not null && VersionScheme.Compare(target, eventVersion) >= 0)
            {
                affected = false;
            }
        }

        return (affected, affected ? fix : null);
    }
}
