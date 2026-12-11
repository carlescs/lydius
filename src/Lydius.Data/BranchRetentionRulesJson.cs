using System.Text.Json;
using Lydius.Core.Contracts;

namespace Lydius.Data;

/// <summary>How <see cref="BranchRetentionRule"/> lists are stored in their <c>jsonb</c> columns (ADR 0061).</summary>
internal static class BranchRetentionRulesJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string Serialize(List<BranchRetentionRule>? rules) => JsonSerializer.Serialize(rules ?? [], Options);

    public static List<BranchRetentionRule> Deserialize(string? json) =>
        string.IsNullOrWhiteSpace(json) ? [] : JsonSerializer.Deserialize<List<BranchRetentionRule>>(json, Options) ?? [];

    public static string? SerializeNullable(List<BranchRetentionRule>? rules) =>
        rules is null ? null : JsonSerializer.Serialize(rules, Options);

    public static List<BranchRetentionRule>? DeserializeNullable(string? json) =>
        string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<List<BranchRetentionRule>>(json, Options);
}
