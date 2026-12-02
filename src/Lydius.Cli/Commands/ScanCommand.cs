using System.CommandLine;
using Lydius.Analyzers.Sca;
using Lydius.Analyzers.Secrets;
using Lydius.Cli.Git;
using Lydius.Cli.Output;
using Lydius.Cli.Server;
using Lydius.Core.Analysis;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;

namespace Lydius.Cli.Commands;

/// <summary>`lydius scan`: analyze the workspace, upload the results and exit with the server's gate status.</summary>
internal static class ScanCommand
{
    public const string ServerVariable = "LYDIUS_SERVER_URL";
    public const string TokenVariable = "LYDIUS_TOKEN";

    public static Command Create(CliEnvironment environment)
    {
        var pathOption = new Option<DirectoryInfo>("--path", "-p")
        {
            Description = "Repository root to scan.",
            DefaultValueFactory = _ => new DirectoryInfo(Directory.GetCurrentDirectory()),
        };

        var serverOption = new Option<Uri?>("--server", "-s")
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

        var tokenOption = new Option<string?>("--token")
        {
            Description = $"Project token. Prefer ${TokenVariable}, which keeps it out of process listings and logs.",
        };

        var branchOption = new Option<string?>("--branch")
        {
            Description = "Branch being scanned. Defaults to $LYDIUS_BRANCH, the CI's branch variables, then the git checkout.",
        };

        var commitOption = new Option<string?>("--commit")
        {
            Description = "Commit SHA being scanned. Defaults to $LYDIUS_COMMIT, the CI's commit variables, then the git checkout.",
        };

        var excludeOption = new Option<string[]>("--exclude")
        {
            Description = "Glob of paths to skip, relative to --path (repeatable), e.g. \"samples/**\".",
            AllowMultipleArgumentsPerToken = true,
        };

        var command = new Command("scan", "Scan the repository, upload the results and apply the quality gate.")
        {
            Options = { pathOption, serverOption, tokenOption, branchOption, commitOption, excludeOption },
        };

        command.SetAction(async (parseResult, ct) =>
        {
            var output = parseResult.InvocationConfiguration.Output;
            var error = parseResult.InvocationConfiguration.Error;
            var directory = parseResult.GetRequiredValue(pathOption);

            if (!directory.Exists)
            {
                error.WriteLine($"Directory not found: {directory.FullName}");
                return ExitCodes.Error;
            }

            var server = parseResult.GetValue(serverOption) ?? ParseServerVariable(environment, error);
            if (server is null)
            {
                error.WriteLine($"error: no Lydius server configured. Pass --server or set ${ServerVariable}.");
                return ExitCodes.Error;
            }

            var token = parseResult.GetValue(tokenOption) ?? environment.Get(TokenVariable);
            if (token is null)
            {
                error.WriteLine($"error: no project token. Set ${TokenVariable} (or pass --token).");
                return ExitCodes.Error;
            }

            var (branch, commit) = await Revision.ResolveAsync(
                parseResult.GetValue(branchOption), parseResult.GetValue(commitOption), environment, directory.FullName, ct);
            if (branch is null || commit is null)
            {
                error.WriteLine("error: could not determine the "
                    + (branch is null ? "branch" : "commit")
                    + ". Run inside a git checkout on a branch, or pass --branch and --commit.");
                return ExitCodes.Error;
            }

            var workspace = new Workspace(directory.FullName);
            var options = new AnalyzerOptions { Exclude = parseResult.GetValue(excludeOption) ?? [] };
            var lydius = environment.CreateServer(server, token);
            output.WriteLine($"Scanning {workspace.RootPath} ({branch} @ {(commit.Length > 7 ? commit[..7] : commit)})");

            try
            {
                var sca = await new ScaAnalyzer(lydius).ScanAsync(workspace, options, ct);
                ScanReport.WriteProblems(error, sca.Problems);
                ScanReport.WriteDependencies(output, sca);

                var secrets = await new SecretsAnalyzer().ScanAsync(workspace, options, ct);
                ScanReport.WriteProblems(error, secrets.Problems);
                ScanReport.WriteSecretsScan(output, secrets);

                // The C# analyzer (M5) adds its findings here.
                var findings = new List<Finding>([.. sca.Findings, .. secrets.Findings]);

                var result = await lydius.UploadAnalysisAsync(
                    new AnalysisUploadRequest(
                        branch,
                        commit,
                        [.. findings.Select(UploadedFinding.From)],
                        [.. sca.Dependencies.Select(UploadedDependency.From)]),
                    ct);

                ScanReport.WriteFindings(output, findings, result.NewFingerprints.ToHashSet(StringComparer.OrdinalIgnoreCase));
                ScanReport.WriteResult(output, result);
                return result.Gate == GateStatus.Passed ? ExitCodes.Success : ExitCodes.GateFailed;
            }
            catch (LydiusServerException ex)
            {
                error.WriteLine($"error: {ex.Message}");
                return ExitCodes.Error;
            }
        });

        return command;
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
