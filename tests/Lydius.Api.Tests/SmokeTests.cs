using System.Net;
using System.Net.Http.Json;

namespace Lydius.Api.Tests;

public sealed class SmokeTests(LydiusApiFactory factory) : IClassFixture<LydiusApiFactory>
{
    [Fact]
    public async Task Liveness_endpoint_returns_ok()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/health/live", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Info_endpoint_returns_product_name()
    {
        using var client = factory.CreateClient();

        var info = await client.GetFromJsonAsync<InfoResponse>(new Uri("/api/info", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal("Lydius", info?.Name);
    }

    private sealed record InfoResponse(string Name, string Version);
}
