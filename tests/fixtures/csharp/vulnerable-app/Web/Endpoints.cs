using System.IO.Compression;
using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Hosting;

namespace VulnerableApp.Web;

public sealed class PortalController : Controller
{
    public IResult Greet(string name) => Results.Content($"<h1>Hello {name}</h1>", "text/html");

    public object RenderBio(IHtmlHelper html, string bio) => html.Raw(bio);

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public IActionResult UpdateProfile(string displayName) => Ok(displayName);

    [HttpGet]
    public byte[] DownloadReport(string file) => System.IO.File.ReadAllBytes(Path.Combine("/var/reports", file));

    public static void ExtractEntry(ZipArchiveEntry entry, string destination) =>
        entry.ExtractToFile(Path.Combine(destination, entry.FullName));

    [HttpPost]
    public async Task UploadAvatar(IFormFile avatar)
    {
        await using var stream = System.IO.File.Create(Path.Combine("/var/uploads", Path.GetFileName(avatar.FileName)));
        await avatar.CopyToAsync(stream);
    }

    [HttpGet]
    public Task<string> Proxy(HttpClient http, string url) => http.GetStringAsync(url);

    [HttpGet]
    public Task<string> LookupUser(HttpClient http, string username) =>
        http.GetStringAsync($"https://directory.internal/users/{username}");

    [HttpPost]
    [DisableRequestSizeLimit]
    public IActionResult IngestRaw() => Ok();

    // Safe variants: HTML encoding, GET antiforgery ignore, Path.GetFileName, extension check, escaped URL, bounded size.
    public IResult GreetSafe(string name) =>
        Results.Content($"<h1>Hello {WebUtility.HtmlEncode(name)}</h1>", "text/html");

    public object RenderStatic(IHtmlHelper html) => html.Raw("<strong>Verified</strong>");

    [HttpGet]
    [IgnoreAntiforgeryToken]
    public IActionResult ReadStatus() => Ok();

    [HttpGet]
    public byte[] DownloadSafe(string file) =>
        System.IO.File.ReadAllBytes(Path.Combine("/var/reports", Path.GetFileName(file)));

    [HttpPost]
    public async Task UploadPdf(IFormFile document)
    {
        var ext = Path.GetExtension(document.FileName);
        if (!string.Equals(ext, ".pdf", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        await using var stream = System.IO.File.Create(Path.Combine("/var/uploads", $"{Guid.NewGuid()}.pdf"));
        await document.CopyToAsync(stream);
    }

    [HttpGet]
    public Task<string> LookupUserSafe(HttpClient http, string username) =>
        http.GetStringAsync($"https://directory.internal/users/{Uri.EscapeDataString(username)}");

    [HttpPost]
    [RequestSizeLimit(10_000_000)]
    public IActionResult IngestBounded() => Ok();
}

public static class WebSetup
{
    public static void MapWebhooks(WebApplication app) =>
        app.MapPost("/webhook", () => Results.Ok()).DisableAntiforgery();

    public static void ConfigureValidation(ApiBehaviorOptions options) =>
        options.SuppressModelStateInvalidFilter = true;

    public static void ConfigureCredentialedCors(CorsPolicyBuilder policy) =>
        policy.SetIsOriginAllowed(_ => true).AllowCredentials();

    public static void ConfigureOpenCors(CorsPolicyBuilder policy) =>
        policy.AllowAnyOrigin();

    public static void ConfigurePipeline(IApplicationBuilder app) =>
        app.UseDeveloperExceptionPage();

    // Safe variants.
    public static void MapSafe(WebApplication app, IWebHostEnvironment env, CorsPolicyBuilder policy)
    {
        app.MapGet("/health", () => Results.Ok()).DisableAntiforgery();
        policy.WithOrigins("https://portal.example.com").AllowCredentials();
        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }
    }
}
