using System.Text.Json;
using System.Text.Json.Serialization;

namespace Lydius.Analyzers.Sca.Osv;

// Subset of the OSV schema (https://ossf.github.io/osv-schema/) that Lydius uses.

public sealed record OsvAdvisory
{
    public required string Id { get; init; }

    public DateTimeOffset Modified { get; init; }

    public DateTimeOffset? Published { get; init; }

    public DateTimeOffset? Withdrawn { get; init; }

    public string? Summary { get; init; }

    public string? Details { get; init; }

    public IReadOnlyList<string> Aliases { get; init; } = [];

    public IReadOnlyList<OsvSeverity> Severity { get; init; } = [];

    public IReadOnlyList<OsvAffected> Affected { get; init; } = [];

    public JsonElement? DatabaseSpecific { get; init; }
}

public sealed record OsvSeverity(string Type, string Score);

public sealed record OsvAffected
{
    /// <summary>Optional in OSV: an entry can describe only GIT ranges of a repository, with no package.</summary>
    public OsvPackage? Package { get; init; }

    public IReadOnlyList<OsvRange> Ranges { get; init; } = [];

    public IReadOnlyList<string> Versions { get; init; } = [];
}

public sealed record OsvPackage(string Ecosystem, string Name, string? Purl = null);

public sealed record OsvRange
{
    /// <summary>SEMVER, ECOSYSTEM or GIT. Only the first two describe package versions.</summary>
    public required string Type { get; init; }

    public IReadOnlyList<OsvEvent> Events { get; init; } = [];
}

/// <summary>Exactly one property is set per event.</summary>
public sealed record OsvEvent
{
    public string? Introduced { get; init; }

    public string? Fixed { get; init; }

    public string? LastAffected { get; init; }

    public string? Limit { get; init; }
}

public static class OsvJson
{
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        AllowTrailingCommas = true,
    };

    public static OsvAdvisory Deserialize(string json) =>
        JsonSerializer.Deserialize<OsvAdvisory>(json, Options) ?? throw new JsonException("Empty OSV document.");

    public static async Task<OsvAdvisory> DeserializeAsync(Stream stream, CancellationToken ct) =>
        await JsonSerializer.DeserializeAsync<OsvAdvisory>(stream, Options, ct).ConfigureAwait(false)
        ?? throw new JsonException("Empty OSV document.");

    /// <summary>
    /// Serializes an OSV <c>affected</c> entry for storage in <c>advisory_packages</c>: keeps only the fields
    /// <see cref="Matching.AffectedVersionMatcher"/> reads (<c>ranges</c> of type SEMVER/ECOSYSTEM and <c>versions</c>),
    /// omitting <c>package</c> (stored in columns), GIT ranges and empty lists.
    /// </summary>
    public static string SerializeAffectedForStorage(OsvAffected affected)
    {
        ArgumentNullException.ThrowIfNull(affected);
        var ranges = affected.Ranges
            .Where(r => r.Type is "SEMVER" or "ECOSYSTEM" && r.Events.Count > 0)
            .ToArray();
        return JsonSerializer.Serialize(
            new CompactAffected(
                ranges.Length > 0 ? ranges : null,
                affected.Versions.Count > 0 ? affected.Versions : null),
            Options);
    }

    private sealed record CompactAffected(IReadOnlyList<OsvRange>? Ranges, IReadOnlyList<string>? Versions);
}
