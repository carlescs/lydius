using System.Globalization;

namespace Lydius.Analyzers.Sca.Osv;

/// <summary>CVSS v3.0/v3.1 base score from a vector string (FIRST CVSS v3.1 specification, section 7).</summary>
public static class Cvss3
{
    public static bool TryGetBaseScore(string? vector, out double score)
    {
        score = 0;
        if (vector is null || !vector.StartsWith("CVSS:3.", StringComparison.Ordinal))
        {
            return false;
        }

        var metrics = ParseMetrics(vector);
        if (!metrics.TryGetValue("S", out var scope) || scope is not ("U" or "C"))
        {
            return false;
        }

        var changed = scope == "C";
        if (Exploitability(metrics, changed) is not { } exploitability
            || Cia(Get(metrics, "C")) is not { } c
            || Cia(Get(metrics, "I")) is not { } i
            || Cia(Get(metrics, "A")) is not { } a)
        {
            return false;
        }

        var iss = 1 - ((1 - c) * (1 - i) * (1 - a));
        var impact = changed
            ? (7.52 * (iss - 0.029)) - (3.25 * Math.Pow(iss - 0.02, 15))
            : 6.42 * iss;

        var combined = changed ? 1.08 * (impact + exploitability) : impact + exploitability;
        score = impact <= 0 ? 0 : RoundUp(Math.Min(combined, 10));
        return true;
    }

    /// <summary>The <c>metric:value</c> pairs after the version prefix.</summary>
    private static Dictionary<string, string> ParseMetrics(string vector)
    {
        var metrics = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var part in vector.Split('/').Skip(1))
        {
            var pair = part.Split(':');
            if (pair.Length == 2)
            {
                metrics[pair[0]] = pair[1];
            }
        }

        return metrics;
    }

    /// <summary>The exploitability sub-score; null when one of its metrics is missing or unknown.</summary>
    private static double? Exploitability(Dictionary<string, string> metrics, bool changed)
    {
        double? av = Get(metrics, "AV") switch { "N" => 0.85, "A" => 0.62, "L" => 0.55, "P" => 0.2, _ => null };
        double? ac = Get(metrics, "AC") switch { "L" => 0.77, "H" => 0.44, _ => null };
        double? pr = PrivilegesRequired(Get(metrics, "PR"), changed);
        double? ui = Get(metrics, "UI") switch { "N" => 0.85, "R" => 0.62, _ => null };
        return 8.22 * av * ac * pr * ui;
    }

    private static double? PrivilegesRequired(string? value, bool changed) => value switch
    {
        "N" => 0.85,
        "L" => changed ? 0.68 : 0.62,
        "H" => changed ? 0.5 : 0.27,
        _ => null,
    };

    private static string? Get(Dictionary<string, string> metrics, string key) =>
        metrics.TryGetValue(key, out var value) ? value : null;

    private static double? Cia(string? value) => value switch { "H" => 0.56, "L" => 0.22, "N" => 0, _ => null };

    /// <summary>"Roundup" as defined in CVSS v3.1 Appendix A (avoids floating-point surprises).</summary>
    private static double RoundUp(double value)
    {
        var scaled = (long)Math.Round(value * 100_000);
        return scaled % 10_000 == 0
            ? scaled / 100_000.0
            : (Math.Floor(scaled / 10_000.0) + 1) / 10.0;
    }

    public static string Format(double score) => score.ToString("0.0", CultureInfo.InvariantCulture);
}
