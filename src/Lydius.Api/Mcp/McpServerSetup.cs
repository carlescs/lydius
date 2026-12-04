using Lydius.Api.Auth;
using Lydius.Api.Settings;
using Lydius.Data;
using ModelContextProtocol.Protocol;

namespace Lydius.Api.Mcp;

/// <summary>
/// The MCP endpoint (ADR 0031): Streamable HTTP at <c>/mcp</c>, stateless (any replica answers any request), for
/// personal access tokens only, and only while an admin has turned it on (Settings → Server).
/// </summary>
internal static class McpServerSetup
{
    public const string Path = "/mcp";

    public static IServiceCollection AddLydiusMcp(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services
            .AddMcpServer(options =>
            {
                options.ServerInfo = new Implementation
                {
                    Name = "lydius",
                    Title = "Lydius",
                    Version = typeof(McpServerSetup).Assembly.GetName().Version?.ToString(3) ?? "0.0.0",
                };
                options.ServerInstructions =
                    "Lydius analyzes repositories for vulnerable dependencies, hard-coded secrets and security issues in C# code. "
                    + "Call list_projects to find the project, list_issues for its open issues (most important first), and get_issue "
                    + "for one issue's code and rule. Paths are relative to the scanned directory, usually the repository root. "
                    + "dismiss_issue marks an issue as a false positive or won't fix, and reopen_issue undoes it: fix issues rather "
                    + "than dismiss them, and dismiss only with the user's agreement.";
            })
            .WithHttpTransport(options => options.Stateless = true)
            .WithTools<LydiusMcpTools>();
        return services;
    }

    /// <summary>Answers 404 on <c>/mcp</c> while the endpoint is turned off, before authentication runs.</summary>
    public static IApplicationBuilder UseMcpSwitch(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            if (context.Request.Path.StartsWithSegments(Path)
                && !await ServerSettingsStore.McpEnabledAsync(context.RequestServices.GetRequiredService<LydiusDbContext>(), context.RequestAborted))
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            await next(context);
        });

    public static void MapLydiusMcp(this IEndpointRouteBuilder app) =>
        app.MapMcp(Path).RequireAuthorization(LydiusAuthentication.McpPolicy);
}
