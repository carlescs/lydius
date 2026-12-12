using System.Xml.Linq;
using Lydius.Api.Tasks;
using Lydius.Api.Users;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Lydius.Api.Tests;

/// <summary>Hosts the API in-memory. Startup migrations are off: no database behind it.</summary>
public sealed class LydiusApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        // Never connected to in these tests; endpoints that need the database get their own fixture later.
        builder.UseSetting("ConnectionStrings:Lydius", "Host=localhost;Database=lydius_tests");
        builder.UseSetting("Lydius:MigrateOnStartup", "false");
        builder.ConfigureServices(InMemoryKeyRepository.Use);
    }
}

/// <summary>Data Protection keys in memory, for hosts without a database (they normally live in PostgreSQL).</summary>
internal sealed class InMemoryKeyRepository : IXmlRepository
{
    private readonly List<XElement> elements = [];

    /// <summary>Keys in memory, no setup-token announcement and no task listener at startup: all would need the database.</summary>
    public static void Use(IServiceCollection services)
    {
        services.Configure<KeyManagementOptions>(options => options.XmlRepository = new InMemoryKeyRepository());
        foreach (var hosted in services.Where(d => d.ImplementationType == typeof(SetupTokenAnnouncer) || d.ImplementationType == typeof(ScheduledTaskListener)).ToList())
        {
            services.Remove(hosted);
        }
    }

    public IReadOnlyCollection<XElement> GetAllElements()
    {
        lock (elements)
        {
            return [.. elements];
        }
    }

    public void StoreElement(XElement element, string friendlyName)
    {
        lock (elements)
        {
            elements.Add(element);
        }
    }
}
