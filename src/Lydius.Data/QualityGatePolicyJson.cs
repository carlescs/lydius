using System.Text.Json;
using Lydius.Core.Contracts;

namespace Lydius.Data;

/// <summary>How <see cref="QualityGatePolicy"/> values are stored in their <c>jsonb</c> columns.</summary>
internal static class QualityGatePolicyJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string Serialize(QualityGatePolicy? policy) =>
        JsonSerializer.Serialize(policy ?? QualityGatePolicy.Default, Options);

    public static QualityGatePolicy Deserialize(string? json) =>
        string.IsNullOrWhiteSpace(json)
            ? QualityGatePolicy.Default
            : JsonSerializer.Deserialize<QualityGatePolicy>(json, Options) ?? QualityGatePolicy.Default;

    public static string? SerializeNullable(QualityGatePolicy? policy) =>
        policy is null ? null : JsonSerializer.Serialize(policy, Options);

    public static QualityGatePolicy? DeserializeNullable(string? json) =>
        string.IsNullOrWhiteSpace(json)
            ? null
            : JsonSerializer.Deserialize<QualityGatePolicy>(json, Options);
}
