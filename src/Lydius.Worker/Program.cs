using Lydius.Data;
using Lydius.Worker;
using Lydius.Worker.Osv;
using Lydius.Worker.Tasks;
using Microsoft.Extensions.Options;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddLydiusData(builder.Configuration.GetConnectionString(DataServiceCollectionExtensions.ConnectionStringName));
builder.Services.AddOptions<AdvisorySyncOptions>().BindConfiguration(AdvisorySyncOptions.SectionName);
builder.Services.AddOptions<RetentionOptions>().BindConfiguration(RetentionOptions.SectionName);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpClient<OsvClient>((services, http) =>
{
    http.BaseAddress = services.GetRequiredService<IOptions<AdvisorySyncOptions>>().Value.BaseUrl;
    http.Timeout = TimeSpan.FromMinutes(10); // all.zip for npm is a few hundred MB
});
builder.Services.AddSingleton<ScheduledTaskReporter>();
builder.Services.AddHostedService<ScheduledTaskRunListener>();
builder.Services.AddScoped<AdvisoryStore>();
builder.Services.AddScoped<ProjectAdvisoryChecker>();
builder.Services.AddScoped<AdvisorySyncService>();
builder.Services.AddScoped<RetentionCleanupService>();
builder.Services.AddHostedService<AdvisorySyncWorker>();
builder.Services.AddHostedService<RetentionWorker>();

await builder.Build().RunAsync();
