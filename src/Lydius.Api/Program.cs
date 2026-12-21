using System.Threading.RateLimiting;
using Lydius.Api.Advisories;
using Lydius.Api.Analyses;
using Lydius.Api.Auth;
using Lydius.Api.Dashboard;
using Lydius.Api.Dependencies;
using Lydius.Api.Endpoints;
using Lydius.Api.Issues;
using Lydius.Api.Live;
using Lydius.Api.Mcp;
using Lydius.Api.Notifications;
using Lydius.Api.Oidc;
using Lydius.Api.Rules;
using Lydius.Api.Tasks;
using Lydius.Api.Users;
using Lydius.Data;
using Lydius.Plugins;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddLydiusData(builder.Configuration.GetConnectionString(DataServiceCollectionExtensions.ConnectionStringName));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddLydiusAuthentication(builder.Configuration);
builder.Services.AddScoped<AdvisoryQueryService>();
builder.Services.AddSingleton<PluginRuleRegistry>();
builder.Services.AddSingleton<IRuleRegistry>(services => services.GetRequiredService<PluginRuleRegistry>());
builder.Services.AddScoped<AnalysisService>();
builder.Services.AddScoped<FixSnippetService>();
builder.Services.AddScoped<IssueQueryService>();
builder.Services.AddScoped<IssueDismissals>();
builder.Services.AddLydiusMcp();
builder.Services.AddScoped<UserAccounts>();
builder.Services.AddScoped<SetupTokens>();
builder.Services.AddLydiusPasskeys();
builder.Services.AddScoped<PasskeyCeremonies>();
builder.Services.AddHostedService<SetupTokenAnnouncer>();
// Sign-in with OpenID Connect providers set up in the settings (ADR 0053).
builder.Services.AddHttpClient(OidcClient.HttpClientName, client =>
{
    client.Timeout = TimeSpan.FromSeconds(15);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("Lydius/1.0");
});
builder.Services.AddSingleton<OidcClient>();
builder.Services.AddSingleton<OidcSecrets>();
builder.Services.AddScoped<OidcFlows>();
// Package registry descriptions, cached in PostgreSQL on upload and demand.
builder.Services.AddOptions<PackageMetadataOptions>().BindConfiguration(PackageMetadataOptions.SectionName);
builder.Services.AddHttpClient(PackageRegistryClient.HttpClientName, (services, client) =>
{
    client.Timeout = services.GetRequiredService<IOptions<PackageMetadataOptions>>().Value.RequestTimeout;
    client.DefaultRequestHeaders.UserAgent.ParseAdd("Lydius/1.0");
});
builder.Services.AddSingleton<PackageRegistryClient>();
builder.Services.AddScoped<PackageMetadataService>();
builder.Services.AddSingleton<PackageMetadataQueue>();
builder.Services.AddHostedService<PackageMetadataWorker>();
// Web push notifications to users' devices (ADR 0028).
builder.Services.AddHttpClient(WebPushSender.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(15));
builder.Services.AddSingleton<PushServiceHosts>();
builder.Services.AddSingleton<PushNotificationQueue>();
builder.Services.AddScoped<WebPushKeys>();
builder.Services.AddScoped<WebPushSender>();
builder.Services.AddScoped<PushNotifier>();
builder.Services.AddHostedService<PushNotificationWorker>();
// Live updates to the dashboard over SignalR (ADR 0056).
builder.Services.AddSignalR();
builder.Services.AddSingleton<LiveUpdates>();
// The worker's scheduled tasks reach the dashboard through PostgreSQL NOTIFY and the live hub (ADR 0066).
builder.Services.AddHostedService<ScheduledTaskListener>();
builder.Services.AddHostedService<Lydius.Api.Advisories.AdvisoryAnalysisListener>();
builder.Services.AddRateLimiter(options =>
{
    // Slows password guessing: a few sign-in attempts per minute and client address.
    var permits = builder.Configuration.GetValue("Lydius:SignInAttemptsPerMinute", 10);
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(AuthEndpoints.SignInRateLimit, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = TimeSpan.FromMinutes(1) }));
});
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks()
    .AddDbContextCheck<LydiusDbContext>("database", tags: ["ready"]);

var app = builder.Build();

app.UseExceptionHandler();
app.UseWebAppStaticFiles();
app.UseMcpSwitch();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Brings the schema up to date before serving (ADR 0011). EF Core takes a database lock, so replicas starting
// together migrate once. Turn off with Lydius:MigrateOnStartup=false to apply migrations as a separate step.
if (app.Configuration.GetValue("Lydius:MigrateOnStartup", defaultValue: true))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<LydiusDbContext>().Database.MigrateAsync();
}

app.MapHealthEndpoints();
app.MapGroup("/api").MapInfoEndpoints().MapAuthEndpoints().MapPasskeyEndpoints().MapOidcEndpoints().MapNotificationEndpoints().MapSetupEndpoints().MapDashboardEndpoints().MapAdvisoryDashboardEndpoints().MapIssueDismissalEndpoints().MapAdvisoryEndpoints().MapAnalysisEndpoints().MapProjectIssueEndpoints().MapPersonalTokenEndpoints().MapAdminEndpoints().MapPluginEndpoints();
app.MapGroup("/api").MapScheduledTaskEndpoints();
app.MapHub<LiveHub>(LiveHub.Path);
app.MapLydiusMcp();
app.MapWebApp();

await app.RunAsync();

/// <summary>Entry point; public so integration tests can use WebApplicationFactory.</summary>
public partial class Program;
