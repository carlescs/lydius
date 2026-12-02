using System.CommandLine;
using Lydius.Analyzers.Sca;
using Lydius.Cli.Output;
using Lydius.Cli.Server;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;

namespace Lydius.Cli.Commands;

/// <summary>`lydius scan`: analyze the workspace and exit with the quality gate status.</summary>
internal static class ScanCommand
{
    public const string ServerEnvironmentVariable = "LYDIUS_SERVER_URL";

    /// <param name="createAdvisorySource">Builds the advisory source for a server URL. Replaced in tests.</param>
    public static Command Create(Func<Uri, IAdvisorySource> createAdvisorySource)
    {
        var pathOption = new Option<DirectoryInfo>("--path", "-p")
        {
            Description = "Repository root to scan.",
            DefaultValueFactory = _ => new DirectoryInfo(Directory.GetCurrentDirectory()),
        };

        var serverOption = new Option<Uri?>("--server", "-s")
        {
            Description = $"Lydius server URL, used to look up advisories. Defaults to ${ServerEnvironmentVariable}.",
            DefaultValueFactory = _ => Environment.GetEnvironmentVariable(ServerEnvironmentVariable) is { Length: > 0 } url
                && Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri : null,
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

        var failOnOption = new Option<Severity>("--fail-on")
        {
            Description = "Fail (exit code 1) when a finding has this severity or higher.",
            DefaultValueFactory = _ => Severity.High,
        };

        var excludeOption = new Option<string[]>("--exclude")
        {
            Description = "Glob of paths to skip, relative to --path (repeatable), e.g. \"samples/**\".",
            AllowMultipleArgumentsPerToken = true,
        };

        var command = new Command("scan", "Scan the repository for vulnerable dependencies.")
        {
            Options = { pathOption, serverOption, failOnOption, excludeOption },
        };

        command.SetAction(async (parseResult, ct) =>
        {
            var output = parseResult.InvocationConfiguration.Output;
            var error = parseResult.InvocationConfiguration.Error;
            var directory = parseResult.GetRequiredValue(pathOption);
            var server = parseResult.GetValue(serverOption);
            var failOn = parseResult.GetValue(failOnOption);
            var options = new AnalyzerOptions { Exclude = parseResult.GetValue(excludeOption) ?? [] };

            if (!directory.Exists)
            {
                error.WriteLine($"Directory not found: {directory.FullName}");
                return ExitCodes.Error;
            }

            var workspace = new Workspace(directory.FullName);
            output.WriteLine($"Scanning {workspace.RootPath}");

            var findings = new List<Finding>();
            if (server is null)
            {
                var collected = await DependencyCollector.CollectAsync(workspace, options, ct);
                ScanReport.WriteProblems(error, collected.Problems);
                if (collected.Dependencies.Count > 0)
                {
                    error.WriteLine(
                        $"warning: {collected.Dependencies.Count} dependencies were not checked for vulnerabilities: "
                        + $"no server configured (--server or ${ServerEnvironmentVariable}).");
                }
            }
            else
            {
                try
                {
                    var result = await new ScaAnalyzer(createAdvisorySource(server)).ScanAsync(workspace, options, ct);
                    ScanReport.WriteProblems(error, result.Problems);
                    ScanReport.WriteDependencies(output, result);
                    findings.AddRange(result.Findings);
                }
                catch (LydiusServerException ex)
                {
                    error.WriteLine($"error: {ex.Message}");
                    return ExitCodes.Error;
                }
            }

            // Later analyzers (secrets M4, C# M5) add their findings here.
            ScanReport.WriteFindings(output, findings);

            // Local gate for now; M2 moves the gate to the server ("no new critical or high issues").
            var failing = findings.Count(f => f.Severity >= failOn);
            output.WriteLine(failing > 0
                ? $"Quality gate: FAILED ({failing} finding(s) at {ScanReport.Label(failOn)} or above)."
                : "Quality gate: PASSED.");
            return failing > 0 ? ExitCodes.GateFailed : ExitCodes.Success;
        });

        return command;
    }
}
