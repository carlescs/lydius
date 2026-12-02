using Lydius.Api.Advisories;
using Lydius.Api.Endpoints;
using Lydius.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddLydiusData(builder.Configuration.GetConnectionString(DataServiceCollectionExtensions.ConnectionStringName));
builder.Services.AddScoped<AdvisoryQueryService>();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks()
    .AddDbContextCheck<LydiusDbContext>("database", tags: ["ready"]);

var app = builder.Build();

app.UseExceptionHandler();
app.UseWebAppStaticFiles();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // Convenience for local dev only; production applies migrations as a deploy step.
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<LydiusDbContext>().Database.MigrateAsync();
}

app.MapHealthEndpoints();
app.MapGroup("/api").MapInfoEndpoints().MapProjectEndpoints().MapAdvisoryEndpoints();
app.MapWebApp();

await app.RunAsync();

/// <summary>Entry point; public so integration tests can use WebApplicationFactory.</summary>
public partial class Program;
