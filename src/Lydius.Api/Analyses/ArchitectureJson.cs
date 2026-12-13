using System.Text.Json;
using Lydius.Core.Contracts;

namespace Lydius.Api.Analyses;

/// <summary>
/// Serializes an analysis's module and type architecture metrics into a canonical JSON <c>ContentBlob</c>,
/// sorted deterministically so identical metrics are stored once (ADR 0037).
/// </summary>
internal static class ArchitectureJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string Serialize(UploadedArchitectureMetrics metrics)
    {
        var canonical = new UploadedArchitectureMetrics(
            [.. metrics.Modules.OrderBy(m => m.Language, StringComparer.Ordinal).ThenBy(m => m.Name, StringComparer.Ordinal)],
            [.. metrics.Types.OrderBy(t => t.FilePath, StringComparer.Ordinal).ThenBy(t => t.Line).ThenBy(t => t.Name, StringComparer.Ordinal)],
            metrics.ModuleEdges is { Count: > 0 } me
                ? [.. me.OrderBy(e => e.Language, StringComparer.Ordinal).ThenBy(e => e.Source, StringComparer.Ordinal).ThenBy(e => e.Target, StringComparer.Ordinal)]
                : null,
            metrics.TypeEdges is { Count: > 0 } te
                ? [.. te.OrderBy(e => e.Language, StringComparer.Ordinal).ThenBy(e => e.Source, StringComparer.Ordinal).ThenBy(e => e.Target, StringComparer.Ordinal)]
                : null);
        return JsonSerializer.Serialize(canonical, Options);
    }

    public static UploadedArchitectureMetrics Deserialize(string json) =>
        JsonSerializer.Deserialize<UploadedArchitectureMetrics>(json, Options) ?? UploadedArchitectureMetrics.Empty;
}
