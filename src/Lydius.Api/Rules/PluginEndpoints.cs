using Lydius.Api.Auth;
using Lydius.Plugins;

namespace Lydius.Api.Rules;

/// <summary>The loaded rule plugins, for Settings → Rules (ADR 0040).</summary>
internal static class PluginEndpoints
{
    public sealed record PluginSummary(string Id, string Name, string Description, string? Version, string Path, int RuleCount);

    public sealed record PluginList(string PluginsPath, IReadOnlyList<PluginSummary> Plugins, IReadOnlyList<PluginProblem> Problems);

    public static IEndpointRouteBuilder MapPluginEndpoints(this IEndpointRouteBuilder api)
    {
        var admin = api.MapGroup("/admin/plugins").RequireAuthorization(LydiusAuthentication.AdminPolicy);

        admin.MapGet("", (PluginRuleRegistry registry) => List(registry, registry));

        admin.MapPost("/reload", (PluginRuleRegistry registry) => List(registry, registry.Reload()));

        return api;
    }

    private static PluginList List(PluginRuleRegistry host, IRuleRegistry registry) => new(
        host.PluginsPath,
        [.. registry.Plugins.Select(p => new PluginSummary(p.Id, p.Name, p.Description, p.Version, p.AssemblyPath, p.Rules.Count))],
        registry.Problems);
}
