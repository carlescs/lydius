using System.CommandLine;
using Lydius.Analyzers.Sca;
using Lydius.Cli.Commands;
using Lydius.Cli.Server;

namespace Lydius.Cli;

internal static class LydiusCommandLine
{
    /// <param name="createAdvisorySource">Advisory source for a server URL; defaults to the Lydius API client.</param>
    public static RootCommand Create(Func<Uri, IAdvisorySource>? createAdvisorySource = null) =>
        new("Lydius: code quality and security analysis for your CI.")
        {
            Subcommands =
            {
                ScanCommand.Create(createAdvisorySource ?? (server => new ApiAdvisorySource(ApiAdvisorySource.CreateHttpClient(server)))),
            },
        };

    /// <summary>
    /// Parses and runs. Invalid arguments exit with <see cref="ExitCodes.Error"/>, not System.CommandLine's
    /// default 1, which CI would read as a failed quality gate.
    /// </summary>
    public static async Task<int> InvokeAsync(
        string[] args, InvocationConfiguration? configuration = null, Func<Uri, IAdvisorySource>? createAdvisorySource = null, CancellationToken ct = default)
    {
        configuration ??= new InvocationConfiguration();
        var parseResult = Create(createAdvisorySource).Parse(args);
        if (parseResult.Errors.Count > 0)
        {
            foreach (var parseError in parseResult.Errors)
            {
                await configuration.Error.WriteLineAsync(parseError.Message.AsMemory(), ct);
            }

            return ExitCodes.Error;
        }

        return await parseResult.InvokeAsync(configuration, ct);
    }
}
