using Lydius.Data;
using Lydius.Worker;
using Lydius.Worker.Osv;
using Microsoft.Extensions.Options;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddLydiusData(builder.Configuration.GetConnectionString(DataServiceCollectionExtensions.ConnectionStringName));
builder.Services.AddOptions<AdvisorySyncOptions>().BindConfiguration(AdvisorySyncOptions.SectionName);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpClient<OsvClient>((services, http) =>
{
    http.BaseAddress = services.GetRequiredService<IOptions<AdvisorySyncOptions>>().Value.BaseUrl;
    http.Timeout = TimeSpan.FromMinutes(10); // all.zip for npm is a few hundred MB
});
builder.Services.AddScoped<AdvisoryStore>();
builder.Services.AddScoped<AdvisorySyncService>();
builder.Services.AddHostedService<AdvisorySyncWorker>();

await builder.Build().RunAsync();
