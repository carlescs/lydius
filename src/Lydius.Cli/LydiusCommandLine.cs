using System.CommandLine;
using Lydius.Cli.Commands;

namespace Lydius.Cli;

internal static class LydiusCommandLine
{
    public static RootCommand Create(CliEnvironment? environment = null)
    {
        environment ??= CliEnvironment.Default;
        return new("Lydius: code quality and security analysis for your CI.")
        {
            Subcommands = { ScanCommand.Create(environment), IssuesCommand.Create(environment) },
        };
    }

    /// <summary>
    /// Parses and runs. Invalid arguments exit with <see cref="ExitCodes.Error"/>, not System.CommandLine's
    /// default 1, which CI would read as a failed quality gate.
    /// </summary>
    public static async Task<int> InvokeAsync(
        string[] args, InvocationConfiguration? configuration = null, CliEnvironment? environment = null, CancellationToken ct = default)
    {
        configuration ??= new InvocationConfiguration();
        var parseResult = Create(environment).Parse(args);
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
