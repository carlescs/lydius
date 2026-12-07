using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Lydius.Core.Contracts;
using Lydius.Core.Dependencies;
using Lydius.Data.Entities;

namespace Lydius.Api.Analyses;

/// <summary>Canonical JSON representation of an analysis's dependency graph stored in <see cref="DependencySnapshot"/>.</summary>
internal static class DependencySnapshotJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static (string Hash, string Json) SerializeCanonical(IReadOnlyList<UploadedDependency> dependencies)
    {
        var items = dependencies
            .Select(d =>
            {
                var dependsOn = (d.DependsOn ?? [])
                    .Select(c => DependencySnapshot.Key(c.Name, c.Version ?? string.Empty))
                    .Distinct(StringComparer.Ordinal)
                    .Order(StringComparer.Ordinal)
                    .ToArray();
                return new SnapshotDependency(
                    d.Ecosystem,
                    d.Name,
                    d.Version,
                    d.IsDirect,
                    d.ManifestPath,
                    dependsOn.Length > 0 ? dependsOn : null);
            })
            .OrderBy(d => d.ManifestPath, StringComparer.Ordinal)
            .ThenBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(d => d.Name, StringComparer.Ordinal)
            .ThenBy(d => d.Version, StringComparer.Ordinal)
            .ThenBy(d => d.Ecosystem)
            .ThenBy(d => d.IsDirect)
            .ToArray();

        var json = JsonSerializer.Serialize(items, Options);
        return (Sha256Hex(json), json);
    }

    public static IReadOnlyList<SnapshotDependency> Deserialize(string? json) =>
        string.IsNullOrEmpty(json)
            ? []
            : JsonSerializer.Deserialize<IReadOnlyList<SnapshotDependency>>(json, Options) ?? [];

    public static string Sha256Hex(string content) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content)));
}

internal sealed record SnapshotDependency(
    Ecosystem Ecosystem,
    string Name,
    string Version,
    bool IsDirect,
    string ManifestPath,
    IReadOnlyList<string>? DependsOn = null);
