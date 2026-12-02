using System.Text.Json;
using Lydius.Core.Findings;

namespace Lydius.Analyzers.Sca.Osv;

/// <summary>
/// Maps an OSV advisory to a Lydius severity, in order of preference:
/// 1. the source database's own rating (GitHub advisories: <c>database_specific.severity</c>);
/// 2. malicious packages (<c>MAL-</c> ids) are always critical;
/// 3. the CVSS v3 base score, using the standard bands;
/// 4. otherwise medium, so unrated advisories are reported but do not fail the gate on their own.
/// </summary>
public static class AdvisorySeverity
{
    public const Severity Unrated = Severity.Medium;

    public static Severity FromOsv(OsvAdvisory advisory)
    {
        ArgumentNullException.ThrowIfNull(advisory);

        if (FromDatabaseRating(advisory.DatabaseSpecific) is { } rated)
        {
            return rated;
        }

        if (advisory.Id.StartsWith("MAL-", StringComparison.Ordinal))
        {
            return Severity.Critical;
        }

        var cvssScores = advisory.Severity
            .Where(s => s.Type is "CVSS_V3")
            .Select(s => Cvss3.TryGetBaseScore(s.Score, out var score) ? score : (double?)null)
            .OfType<double>()
            .ToList();

        return cvssScores.Count > 0 ? FromCvssScore(cvssScores.Max()) : Unrated;
    }

    public static Severity FromCvssScore(double score) => score switch
    {
        >= 9.0 => Severity.Critical,
        >= 7.0 => Severity.High,
        >= 4.0 => Severity.Medium,
        > 0 => Severity.Low,
        _ => Severity.Info,
    };

    private static Severity? FromDatabaseRating(JsonElement? databaseSpecific)
    {
        if (databaseSpecific is not { ValueKind: JsonValueKind.Object } element
            || !element.TryGetProperty("severity", out var severity)
            || severity.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return severity.GetString()?.ToUpperInvariant() switch
        {
            "CRITICAL" => Severity.Critical,
            "HIGH" => Severity.High,
            "MODERATE" or "MEDIUM" => Severity.Medium,
            "LOW" => Severity.Low,
            _ => null,
        };
    }
}
