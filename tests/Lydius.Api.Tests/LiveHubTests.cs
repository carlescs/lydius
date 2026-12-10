using System.Net;
using Lydius.Testing;

namespace Lydius.Api.Tests;

/// <summary>Who may connect to the dashboard's live updates (ADR 0055).</summary>
public sealed class LiveHubTests(LydiusTestServer server) : IClassFixture<LydiusTestServer>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly Uri Negotiate = new("/api/live/negotiate?negotiateVersion=1", UriKind.Relative);

    [Fact]
    public async Task Signed_in_users_connect()
    {
        var (_, user) = await server.CreateSignedInUserAsync(isAdmin: false);
        using (user)
        {
            var response = await user.PostAsync(Negotiate, null, Ct);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }

    [Fact]
    public async Task Anonymous_callers_and_project_tokens_do_not()
    {
        var (_, projectToken) = await server.CreateProjectAsync();
        using var anonymous = server.CreateClient();
        using var ci = server.CreateClient(projectToken);

        var anonymousResponse = await anonymous.PostAsync(Negotiate, null, Ct);
        var ciResponse = await ci.PostAsync(Negotiate, null, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, ciResponse.StatusCode);
    }
}
