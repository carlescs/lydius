using System.CommandLine;
using Lydius.Cli.Commands;

namespace Lydius.Cli;

internal static class LydiusCommandLine
{
    public static RootCommand Create() =>
        new("Lydius: code quality and security analysis for your CI.")
        {
            Subcommands = { ScanCommand.Create() },
        };
}
