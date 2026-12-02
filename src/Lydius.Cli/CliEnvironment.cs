using Lydius.Cli.Server;

namespace Lydius.Cli;

/// <summary>Everything the CLI reads from outside its arguments. Tests substitute both parts.</summary>
/// <param name="GetVariable">Environment variable lookup.</param>
/// <param name="CreateServer">Server client for a URL and project token.</param>
internal sealed record CliEnvironment(Func<string, string?> GetVariable, Func<Uri, string, ILydiusServer> CreateServer)
{
    public static CliEnvironment Default { get; } = new(
        Environment.GetEnvironmentVariable,
        (server, token) => new LydiusApiClient(LydiusApiClient.CreateHttpClient(server, token)));

    public string? Get(string name) => GetVariable(name) is { Length: > 0 } value ? value.Trim() : null;
}
