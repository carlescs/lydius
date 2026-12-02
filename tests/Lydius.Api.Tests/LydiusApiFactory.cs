using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Lydius.Api.Tests;

/// <summary>Hosts the API in-memory. Uses the "Testing" environment, so no migrations run on startup.</summary>
public sealed class LydiusApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        // Never connected to in these tests; endpoints that need the database get their own fixture later.
        builder.UseSetting("ConnectionStrings:Lydius", "Host=localhost;Database=lydius_tests");
    }
}
