namespace Lydius.Api.Endpoints;

/// <summary>
/// Serves the Angular dashboard from wwwroot (copied there by the Docker build), so API and UI
/// share one container and one origin. In development the UI runs on `ng serve` instead.
/// </summary>
internal static class WebAppEndpoints
{
    public static IApplicationBuilder UseWebAppStaticFiles(this IApplicationBuilder app) =>
        app.UseDefaultFiles().UseStaticFiles();

    public static IEndpointRouteBuilder MapWebApp(this IEndpointRouteBuilder app)
    {
        // Unknown API and health routes are real 404s, never the SPA page.
        app.MapFallback("/api/{**path}", () => Results.NotFound()).AllowAnonymous();
        app.MapFallback("/health/{**path}", () => Results.NotFound()).AllowAnonymous();

        // Any other route without a file extension is an Angular client-side route.
        app.MapFallbackToFile("index.html");

        return app;
    }
}
