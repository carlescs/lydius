using System.Reflection;

namespace Lydius.Api.Endpoints;

internal static class InfoEndpoints
{
    public sealed record ServerInfo(string Name, string Version);

    public static IEndpointRouteBuilder MapInfoEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapGet("/info", () =>
        {
            var version = typeof(InfoEndpoints).Assembly
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";
            return new ServerInfo("Lydius", version);
        }).AllowAnonymous();

        return api;
    }
}
