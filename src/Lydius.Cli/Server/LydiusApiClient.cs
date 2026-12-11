using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Lydius.Core.Contracts;

namespace Lydius.Cli.Server;

/// <summary>HTTP client for the Lydius API, authenticated with a project token.</summary>
internal sealed class LydiusApiClient(HttpClient http) : ILydiusServer
{
    public async Task<IReadOnlyList<AdvisoryMatch>> QueryAsync(IReadOnlyList<PackageVersion> packages, CancellationToken ct)
    {
        var matches = new List<AdvisoryMatch>();
        foreach (var batch in packages.Chunk(AdvisoryQueryRequest.MaxPackages))
        {
            var body = await PostAsync<AdvisoryQueryResponse>("api/advisories/query", new AdvisoryQueryRequest(batch), "the advisory query", ct);
            matches.AddRange(body.Matches);
        }

        return matches;
    }

    public async Task<ProjectRulesResponse> GetProjectRulesAsync(CancellationToken ct)
    {
        var body = await SendAsync<ProjectRulesResponse>(
            () => http.GetAsync(new Uri("api/project/rules", UriKind.Relative), ct), "the rules request", ct, notFoundIsEmpty: true);
        return body is null
            ? new ProjectRulesResponse([], AnalysisExclusions: [], CoverageExclusions: [])
            : body with
            {
                DisabledRules = body.DisabledRules ?? [],
                AnalysisExclusions = body.AnalysisExclusions ?? [],
                CoverageExclusions = body.CoverageExclusions ?? [],
            };
    }

    public Task<ProjectBaselineResponse?> GetBaselineAsync(string branch, string? targetBranch, CancellationToken ct)
    {
        var query = "branch=" + Uri.EscapeDataString(branch)
            + (string.IsNullOrWhiteSpace(targetBranch) ? string.Empty : "&targetBranch=" + Uri.EscapeDataString(targetBranch));
        return SendAsync<ProjectBaselineResponse>(
            () => http.GetAsync(new Uri("api/project/baseline?" + query, UriKind.Relative), ct), "the baseline request", ct, notFoundIsEmpty: true);
    }

    public Task<AnalysisUploadResponse> UploadAnalysisAsync(AnalysisUploadRequest analysis, CancellationToken ct) =>
        PostAsync<AnalysisUploadResponse>("api/analyses", analysis, "the analysis upload", ct);

    public Task UploadFixesAsync(Guid analysisId, FixesUploadRequest fixes, CancellationToken ct) =>
        PostAsync<FixesUploadResponse>($"api/analyses/{analysisId}/fixes", fixes, "the upload of fixed code", ct);

    public async Task<ProjectIssuesResponse> GetIssuesAsync(IssueListQuery query, CancellationToken ct) =>
        (await SendAsync<ProjectIssuesResponse>(
            () => http.GetAsync(new Uri("api/project/issues?" + query.ToQueryString(), UriKind.Relative), ct), "the issues request", ct))!;

    public async Task<ProjectIssueDetail> GetIssueAsync(long id, CancellationToken ct) =>
        (await SendAsync<ProjectIssueDetail>(
            () => http.GetAsync(new Uri($"api/project/issues/{id}", UriKind.Relative), ct), $"the request for issue {id}", ct))!;

    private async Task<T> PostAsync<T>(string path, object body, string what, CancellationToken ct) =>
        (await SendAsync<T>(() => http.PostAsJsonAsync(new Uri(path, UriKind.Relative), body, ct), what, ct))!;

    /// <param name="notFoundIsEmpty">Answer null to a 404, from a server that predates the endpoint.</param>
    private async Task<T?> SendAsync<T>(Func<Task<HttpResponseMessage>> send, string what, CancellationToken ct, bool notFoundIsEmpty = false)
    {
        HttpResponseMessage response;
        try
        {
            response = await send();
        }
        catch (HttpRequestException ex)
        {
            throw new LydiusServerException($"Could not reach the Lydius server at {http.BaseAddress}: {ex.Message}", ex);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new LydiusServerException($"The Lydius server at {http.BaseAddress} did not answer {what} in time.", ex);
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                throw new LydiusServerException("The Lydius server rejected the project token (401). Check --token / LYDIUS_TOKEN.");
            }

            if (notFoundIsEmpty && response.StatusCode == HttpStatusCode.NotFound)
            {
                return default;
            }

            if (!response.IsSuccessStatusCode)
            {
                var detail = ProblemDetail(await response.Content.ReadAsStringAsync(ct));
                detail = detail.Length > 1000 ? detail[..1000] + "…" : detail;
                if (response.StatusCode == HttpStatusCode.NotFound && string.IsNullOrWhiteSpace(detail))
                {
                    detail = "The server may be older than this CLI.";
                }

                throw new LydiusServerException(
                    $"The Lydius server answered {(int)response.StatusCode} {response.ReasonPhrase} to {what}."
                    + (string.IsNullOrWhiteSpace(detail) ? string.Empty : $" {detail}"));
            }

            if (response.StatusCode == HttpStatusCode.NoContent)
            {
                return default;
            }

            return await response.Content.ReadFromJsonAsync<T>(ct)
                ?? throw new LydiusServerException($"The Lydius server sent an empty response to {what}.");
        }
    }

    /// <summary>The <c>detail</c> of a problem details body (RFC 9457), else the body as it is.</summary>
    internal static string ProblemDetail(string body)
    {
        try
        {
            using var json = System.Text.Json.JsonDocument.Parse(body);
            if (json.RootElement.ValueKind == System.Text.Json.JsonValueKind.Object
                && json.RootElement.TryGetProperty("detail", out var detail)
                && detail.ValueKind == System.Text.Json.JsonValueKind.String)
            {
                return detail.GetString() ?? body;
            }
        }
        catch (System.Text.Json.JsonException)
        {
            // Not JSON: show it as it is.
        }

        return body;
    }

    /// <summary>HTTP client for a server URL and token. Paths resolve relative to the URL, so a sub-path base works.</summary>
    public static HttpClient CreateHttpClient(Uri server, string token)
    {
        var baseAddress = server.AbsoluteUri.EndsWith('/') ? server : new Uri(server.AbsoluteUri + "/");
        var http = new HttpClient { BaseAddress = baseAddress, Timeout = TimeSpan.FromSeconds(100) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"lydius-cli/{typeof(LydiusApiClient).Assembly.GetName().Version?.ToString(3)}");
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return http;
    }
}
