using Lydius.Data;
using Lydius.Worker;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddLydiusData(builder.Configuration.GetConnectionString(DataServiceCollectionExtensions.ConnectionStringName));
builder.Services.Configure<AdvisorySyncOptions>(builder.Configuration.GetSection(AdvisorySyncOptions.SectionName));
builder.Services.AddHostedService<AdvisorySyncWorker>();

await builder.Build().RunAsync();
