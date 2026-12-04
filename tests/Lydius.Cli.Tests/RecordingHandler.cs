using System.Net;
using System.Text;

namespace Lydius.Cli.Tests;

/// <summary>Answers HTTP requests with <c>respond</c> and records each with its body, for the code host client tests.</summary>
internal sealed class RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
{
    public List<(HttpRequestMessage Request, string? Body)> Requests { get; } = [];

    public static HttpResponseMessage Json(string json) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    /// <summary>An HTTP client over this handler with the base address and headers of <paramref name="configured"/>.</summary>
    public HttpClient ClientLike(HttpClient configured)
    {
        var http = new HttpClient(this) { BaseAddress = configured.BaseAddress };
        foreach (var header in configured.DefaultRequestHeaders)
        {
            http.DefaultRequestHeaders.TryAddWithoutValidation(header.Key, header.Value);
        }

        configured.Dispose();
        return http;
    }

    public string Line(int index) => $"{Requests[index].Request.Method} {Requests[index].Request.RequestUri!.PathAndQuery}";

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Add((request, body));
        return respond(request);
    }
}
