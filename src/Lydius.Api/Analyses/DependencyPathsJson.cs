using System.Text.Json;
using Lydius.Core.Dependencies;

namespace Lydius.Api.Analyses;

/// <summary>Stores a finding's dependency paths in its jsonb column, in the API's JSON shape.</summary>
internal static class DependencyPathsJson
{
    public static string? Serialize(IReadOnlyList<IReadOnlyList<PackageRef>>? paths) =>
        paths is { Count: > 0 } ? JsonSerializer.Serialize(paths, JsonSerializerOptions.Web) : null;

    public static IReadOnlyList<IReadOnlyList<PackageRef>> Deserialize(string? json) =>
        json is null ? [] : JsonSerializer.Deserialize<IReadOnlyList<IReadOnlyList<PackageRef>>>(json, JsonSerializerOptions.Web) ?? [];
}
