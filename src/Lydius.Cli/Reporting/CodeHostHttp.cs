using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Lydius.Cli.Reporting;

/// <summary>JSON over HTTP for the code host clients, with errors as <see cref="CodeHostException"/>.</summary>
internal sealed class CodeHostHttp(HttpClient http, string hostName, JsonSerializerOptions json)
{
    public const int PageSize = 100;
    public const int MaxPages = 30;

    public Uri? BaseAddress => http.BaseAddress;

    public async Task<T> SendAsync<T>(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        using var response = await SendRawAsync(method, path, body, ct);
        if (typeof(T) == typeof(JsonElement) && response.Content.Headers.ContentLength == 0)
        {
            return default!;
        }

        return await response.Content.ReadFromJsonAsync<T>(json, ct)
            ?? throw new CodeHostException((int)response.StatusCode, $"{hostName} sent an empty response to {method} {Plain(path)}.");
    }

    public async Task SendAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        using var response = await SendRawAsync(method, path, body, ct);
    }

    /// <summary>All pages of a list that takes <c>per_page</c> and <c>page</c> (GitHub, GitLab).</summary>
    public async Task<List<T>> ListAsync<T>(string path, CancellationToken ct)
    {
        var items = new List<T>();
        var separator = path.Contains('?', StringComparison.Ordinal) ? '&' : '?';
        for (var page = 1; page <= MaxPages; page++)
        {
            var batch = await SendAsync<List<T>>(HttpMethod.Get, $"{path}{separator}per_page={PageSize}&page={page}", null, ct);
            items.AddRange(batch);
            if (batch.Count < PageSize)
            {
                break;
            }
        }

        return items;
    }

    private async Task<HttpResponseMessage> SendRawAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, new Uri(path, UriKind.Relative));
        if (body is not null)
        {
            // Buffered, so the request has a Content-Length: some proxies in front of self-hosted servers reject chunked bodies.
            request.Content = new StringContent(JsonSerializer.Serialize(body, body.GetType(), json), Encoding.UTF8, "application/json");
        }

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, ct);
        }
        catch (HttpRequestException ex)
        {
            throw new CodeHostException(null, $"Could not reach {hostName} at {http.BaseAddress}: {ex.Message}", ex);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new CodeHostException(null, $"{hostName} did not answer {method} {Plain(path)} in time.", ex);
        }

        if (!response.IsSuccessStatusCode)
        {
            using (response)
            {
                var detail = await response.Content.ReadAsStringAsync(ct);
                detail = detail.Length > 300 ? detail[..300] + "…" : detail;
                throw new CodeHostException(
                    (int)response.StatusCode,
                    $"{hostName} answered {(int)response.StatusCode} {response.ReasonPhrase} to {method} {Plain(path)}. {detail}".TrimEnd());
            }
        }

        return response;
    }

    private static string Plain(string path) => path.Split('?')[0];

    /// <summary>An HTTP client for a host's API root, with the CLI's user agent and a 30-second timeout.</summary>
    public static HttpClient CreateClient(Uri apiUrl)
    {
        var baseAddress = apiUrl.AbsoluteUri.EndsWith('/') ? apiUrl : new Uri(apiUrl.AbsoluteUri + "/");
        var http = new HttpClient { BaseAddress = baseAddress, Timeout = TimeSpan.FromSeconds(30) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"lydius-cli/{typeof(CodeHostHttp).Assembly.GetName().Version?.ToString(3)}");
        http.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        return http;
    }
}
