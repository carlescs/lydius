using System.Net;

namespace Lydius.Testing;

/// <summary>Serves canned responses by request path; anything else is 404. Records requested paths.</summary>
internal sealed class FakeHttpHandler : HttpMessageHandler
{
    private readonly Dictionary<string, Func<HttpResponseMessage>> routes = new(StringComparer.Ordinal);

    public List<string> Requests { get; } = [];

    public FakeHttpHandler Map(string path, Func<HttpResponseMessage> response)
    {
        routes[path] = response;
        return this;
    }

    public FakeHttpHandler MapBytes(string path, byte[] body) =>
        Map(path, () => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(body) });

    public FakeHttpHandler MapText(string path, string body) =>
        Map(path, () => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) });

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = Uri.UnescapeDataString(request.RequestUri!.AbsolutePath);
        lock (Requests)
        {
            Requests.Add(path);
        }

        return Task.FromResult(routes.TryGetValue(path, out var response)
            ? response()
            : new HttpResponseMessage(HttpStatusCode.NotFound) { RequestMessage = request });
    }
}
