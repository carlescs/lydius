using Lydius.Api.Advisories;
using Lydius.Api.Analyses;
using Lydius.Api.Auth;
using Lydius.Api.Dashboard;
using Lydius.Api.Endpoints;
using Lydius.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddLydiusData(builder.Configuration.GetConnectionString(DataServiceCollectionExtensions.ConnectionStringName));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddLydiusAuthentication(builder.Configuration);
builder.Services.AddScoped<AdvisoryQueryService>();
builder.Services.AddScoped<AnalysisService>();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks()
    .AddDbContextCheck<LydiusDbContext>("database", tags: ["ready"]);

var app = builder.Build();

app.UseExceptionHandler();
app.UseWebAppStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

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
app.MapGroup("/api").MapInfoEndpoints().MapDashboardEndpoints().MapAdvisoryEndpoints().MapAnalysisEndpoints().MapAdminEndpoints();
app.MapWebApp();

await app.RunAsync();

/// <summary>Entry point; public so integration tests can use WebApplicationFactory.</summary>
public partial class Program;
