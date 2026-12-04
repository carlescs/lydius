using System.CommandLine;

namespace Lydius.Cli.Commands;

/// <summary><c>--server</c> and <c>--token</c>, shared by the commands that talk to a Lydius server.</summary>
internal sealed class ServerOptions
{
    public const string ServerVariable = "LYDIUS_SERVER_URL";
    public const string TokenVariable = "LYDIUS_TOKEN";

    public Option<Uri?> Server { get; } = new("--server", "-s")
    {
        Description = $"Lydius server URL. Defaults to ${ServerVariable}.",
        CustomParser = result =>
        {
            var text = result.Tokens.Single().Value;
            if (Uri.TryCreate(text, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https")
            {
                return uri;
            }

            result.AddError($"--server must be an absolute http(s) URL, got '{text}'.");
            return null;
        },
    };

    public Option<string?> Token { get; } = new("--token")
    {
        Description = $"Project token. Prefer ${TokenVariable}, which keeps it out of process listings and logs.",
    };

    /// <summary>The server URL and token from the options or the environment; null (after an error message) when one is missing.</summary>
    public (Uri Server, string Token)? Resolve(ParseResult parseResult, CliEnvironment environment, TextWriter error)
    {
        var server = parseResult.GetValue(Server) ?? ParseServerVariable(environment, error);
        if (server is null)
        {
            error.WriteLine($"error: no Lydius server configured. Pass --server or set ${ServerVariable}.");
            return null;
        }

        var token = parseResult.GetValue(Token) ?? environment.Get(TokenVariable);
        if (token is null)
        {
            error.WriteLine($"error: no project token. Set ${TokenVariable} (or pass --token).");
            return null;
        }

        return (server, token);
    }

    private static Uri? ParseServerVariable(CliEnvironment environment, TextWriter error)
    {
        if (environment.Get(ServerVariable) is not { } value)
        {
            return null;
        }

        if (Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https")
        {
            return uri;
        }

        error.WriteLine($"warning: ignoring ${ServerVariable}: '{value}' is not an absolute http(s) URL.");
        return null;
    }
}
