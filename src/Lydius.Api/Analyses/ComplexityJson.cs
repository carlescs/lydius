using System.Text.Json;
using Lydius.Core.Findings;

namespace Lydius.Api.Analyses;

/// <summary>Stores a finding's cyclomatic complexity breakdown in its jsonb column, in the API's JSON shape.</summary>
internal static class ComplexityJson
{
    public static string? Serialize(ComplexityBreakdown? complexity) =>
        complexity is null ? null : JsonSerializer.Serialize(complexity, JsonSerializerOptions.Web);

    public static ComplexityBreakdown? Deserialize(string? json) =>
        json is null ? null : JsonSerializer.Deserialize<ComplexityBreakdown>(json, JsonSerializerOptions.Web);
}
