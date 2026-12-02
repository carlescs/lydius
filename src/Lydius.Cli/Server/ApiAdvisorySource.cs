using System.Net.Http.Json;
using Lydius.Analyzers.Sca;
using Lydius.Core.Contracts;

namespace Lydius.Cli.Server;

/// <summary>Looks up advisories through the Lydius API (<c>POST /api/advisories/query</c>), in batches.</summary>
internal sealed class ApiAdvisorySource(HttpClient http) : IAdvisorySource
{
    public async Task<IReadOnlyList<AdvisoryMatch>> QueryAsync(IReadOnlyList<PackageVersion> packages, CancellationToken ct)
    {
        var matches = new List<AdvisoryMatch>();
        foreach (var batch in packages.Chunk(AdvisoryQueryRequest.MaxPackages))
        {
            HttpResponseMessage response;
            try
            {
                response = await http.PostAsJsonAsync(
                    new Uri("api/advisories/query", UriKind.Relative), new AdvisoryQueryRequest(batch), ct);
            }
            catch (HttpRequestException ex)
            {
                throw new LydiusServerException($"Could not reach the Lydius server at {http.BaseAddress}: {ex.Message}", ex);
            }
            catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
            {
                throw new LydiusServerException($"The Lydius server at {http.BaseAddress} did not answer in time.", ex);
            }

            using (response)
            {
                if (!response.IsSuccessStatusCode)
                {
                    throw new LydiusServerException(
                        $"The Lydius server answered {(int)response.StatusCode} {response.ReasonPhrase} to the advisory query.");
                }

                var body = await response.Content.ReadFromJsonAsync<AdvisoryQueryResponse>(ct)
                    ?? throw new LydiusServerException("The Lydius server sent an empty advisory response.");
                matches.AddRange(body.Matches);
            }
        }

        return matches;
    }

    /// <summary>HTTP client for a server URL. Paths are resolved relative to it, so a sub-path base works too.</summary>
    public static HttpClient CreateHttpClient(Uri server)
    {
        var baseAddress = server.AbsoluteUri.EndsWith('/') ? server : new Uri(server.AbsoluteUri + "/");
        var http = new HttpClient { BaseAddress = baseAddress, Timeout = TimeSpan.FromSeconds(100) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"lydius-cli/{typeof(ApiAdvisorySource).Assembly.GetName().Version?.ToString(3)}");
        return http;
    }
}
