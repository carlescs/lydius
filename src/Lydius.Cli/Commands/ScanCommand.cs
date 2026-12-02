using System.CommandLine;
using Lydius.Core.Analysis;

namespace Lydius.Cli.Commands;

/// <summary>`lydius scan`: analyze the workspace, upload results, and exit with the gate status.</summary>
internal static class ScanCommand
{
    public static Command Create()
    {
        var pathOption = new Option<DirectoryInfo>("--path", "-p")
        {
            Description = "Repository root to scan.",
            DefaultValueFactory = _ => new DirectoryInfo(Directory.GetCurrentDirectory()),
        };

        var serverOption = new Option<Uri?>("--server", "-s")
        {
            Description = "Lydius server URL. When omitted, results are only printed locally.",
        };

        var command = new Command("scan", "Scan the repository for vulnerable dependencies, secrets and code issues.")
        {
            Options = { pathOption, serverOption },
        };

        command.SetAction((parseResult, ct) =>
        {
            var output = parseResult.InvocationConfiguration.Output;
            var error = parseResult.InvocationConfiguration.Error;
            var directory = parseResult.GetRequiredValue(pathOption);

            if (!directory.Exists)
            {
                error.WriteLine($"Directory not found: {directory.FullName}");
                return Task.FromResult(ExitCodes.Error);
            }

            var workspace = new Workspace(directory.FullName);
            output.WriteLine($"Scanning {workspace.RootPath}");

            // Analyzers (M1, M4, M5) and upload (M2) are wired in here as they land.
            output.WriteLine("No analyzers are enabled yet.");
            return Task.FromResult(ExitCodes.Success);
        });

        return command;
    }
}
