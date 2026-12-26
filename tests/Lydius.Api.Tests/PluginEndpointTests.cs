using System.Net;
using System.Net.Http.Json;
using Lydius.Api.Rules;
using Lydius.Testing;

namespace Lydius.Api.Tests;

/// <summary>The rule plugins the server read from its plugins folder (ADR 0040).</summary>
public sealed class PluginEndpointTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Admins_see_the_first_party_plugins()
    {
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        var list = (await admin.GetFromJsonAsync<PluginEndpoints.PluginList>("/api/admin/plugins", Ct))!;

        Assert.Empty(list.Problems);
        Assert.Equal(
            [("lydius.csharp", 371), ("lydius.go", 85), ("lydius.java", 517), ("lydius.secrets", 14), ("lydius.typescript", 440), ("lydius.web", 121)],
            list.Plugins.Select(p => (p.Id, p.RuleCount)).OrderBy(p => p.Id, StringComparer.Ordinal));
    }

    [Fact]
    public async Task Admins_reload_the_plugins()
    {
        using var admin = server.CreateClient(LydiusTestServer.AdminKey);

        var response = await admin.PostAsync(new Uri("/api/admin/plugins/reload", UriKind.Relative), null, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(6, (await response.Content.ReadFromJsonAsync<PluginEndpoints.PluginList>(Ct))!.Plugins.Count);
    }

    [Fact]
    public async Task Plugins_are_for_admins_only()
    {
        using var anonymous = server.CreateClient(bearerToken: null);

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(new Uri("/api/admin/plugins", UriKind.Relative), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsync(new Uri("/api/admin/plugins/reload", UriKind.Relative), null, Ct)).StatusCode);
    }
}
