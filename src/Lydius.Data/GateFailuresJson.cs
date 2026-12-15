using System.Text.Json;
using Lydius.Core.Contracts;

namespace Lydius.Data;

/// <summary>How an analysis's <see cref="GateFailure"/>s are stored in their <c>jsonb</c> column (ADR 0070).</summary>
internal static class GateFailuresJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string Serialize(IReadOnlyList<GateFailure>? failures) =>
        JsonSerializer.Serialize(failures ?? [], Options);

    public static IReadOnlyList<GateFailure> Deserialize(string? json) =>
        string.IsNullOrWhiteSpace(json)
            ? []
            : JsonSerializer.Deserialize<GateFailure[]>(json, Options) ?? [];
}
