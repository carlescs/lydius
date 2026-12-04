using System.CommandLine;
using Lydius.Analyzers.CSharp;
using Lydius.Analyzers.Sca;
using Lydius.Analyzers.Secrets;
using Lydius.Cli.Git;
using Lydius.Cli.AzureDevOps;
using Lydius.Cli.GitHub;
using Lydius.Cli.GitLab;
using Lydius.Cli.Output;
using Lydius.Cli.Server;
using Lydius.Cli.Snippets;
using Lydius.Core.Analysis;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Core.Rules;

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

        var mergeRequestOption = new Option<string?>("--merge-request")
        {
            Description = $"Number of the merge (pull) request being scanned, compared with its target branch. Defaults to ${Revision.MergeRequestVariable}, then the CI's merge request variables.",
        };

        var targetBranchOption = new Option<string?>("--target-branch")
        {
            Description = $"Target branch of that merge request. Defaults to ${Revision.TargetBranchVariable}, then the CI's merge request variables.",
        };

        var excludeOption = new Option<string[]>("--exclude")
        {
            Description = "Glob of paths to skip, relative to --path (repeatable), e.g. \"samples/**\".",
            AllowMultipleArgumentsPerToken = true,
        };

        var solutionOption = new Option<string?>("--solution")
        {
            Description = "C# solution (.sln, .slnx) or project to analyze, relative to --path. Defaults to the solutions at the root, else every .csproj.",
        };

        var noGitHubOption = new Option<bool>("--no-github")
        {
            Description = "In GitHub Actions, don't create a check run or comment on the pull request (they need GITHUB_TOKEN).",
        };

        var noGitLabOption = new Option<bool>("--no-gitlab")
        {
            Description = $"In GitLab CI, don't set a commit status or comment on the merge request (they need ${GitLabContext.TokenVariable}).",
        };

        var noAzureDevOpsOption = new Option<bool>("--no-azure-devops")
        {
            Description = "In Azure Pipelines, don't set a status or comment on the pull request (they need SYSTEM_ACCESSTOKEN).",
        };

        var noSnippetsOption = new Option<bool>("--no-snippets")
        {
            Description = "Don't upload the lines of code around each finding (secrets in them are always masked). The dashboard then shows no code.",
        };

        var command = new Command("scan", "Scan the repository, upload the results and apply the quality gate.")
        {
            Options =
            {
                pathOption, serverOption, tokenOption, branchOption, commitOption, mergeRequestOption, targetBranchOption,
                excludeOption, solutionOption, noGitHubOption, noGitLabOption, noAzureDevOpsOption, noSnippetsOption,
            },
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

            var (mergeRequest, mergeRequestError) = Revision.ResolveMergeRequest(
                parseResult.GetValue(mergeRequestOption), parseResult.GetValue(targetBranchOption), environment, branch);
            if (mergeRequestError is not null)
            {
                error.WriteLine($"error: {mergeRequestError}");
                return ExitCodes.Error;
            }

            var workspace = new Workspace(directory.FullName);
            var options = new AnalyzerOptions { Exclude = parseResult.GetValue(excludeOption) ?? [] };
            var lydius = environment.CreateServer(server, token);
            output.WriteLine($"Scanning {workspace.RootPath} ({branch} @ {(commit.Length > 7 ? commit[..7] : commit)})"
                + (mergeRequest is null ? string.Empty : $" for merge request {mergeRequest.Id} into {mergeRequest.TargetBranch}"));

            try
            {
                var disabled = (await lydius.GetDisabledRulesAsync(ct)).ToHashSet(StringComparer.Ordinal);
                if (disabled.Count > 0)
                {
                    output.WriteLine($"Rules turned off for this project: {string.Join(", ", disabled.Order(StringComparer.Ordinal))}");
                }

                var sca = await new ScaAnalyzer(lydius).ScanAsync(workspace, options, ct);
                ScanReport.WriteProblems(error, sca.Problems);
                ScanReport.WriteDependencies(output, sca);

                var secrets = await new SecretsAnalyzer().ScanAsync(workspace, options, ct);
                ScanReport.WriteProblems(error, secrets.Problems);
                ScanReport.WriteSecretsScan(output, secrets);

                var csharp = await new CSharpAnalyzer(parseResult.GetValue(solutionOption)).ScanAsync(workspace, options, ct);
                ScanReport.WriteProblems(error, csharp.Problems);
                ScanReport.WriteCSharpScan(output, csharp);

                var findings = Merge(Enabled(sca.Findings, disabled), Enabled(secrets.Findings, disabled), Enabled(csharp.Findings, disabled));
                var snippets = parseResult.GetValue(noSnippetsOption)
                    ? new Dictionary<Finding, CodeSnippet>()
                    : await SnippetCollector.CollectAsync(workspace.RootPath, findings, ct);

                var result = await lydius.UploadAnalysisAsync(
                    new AnalysisUploadRequest(
                        branch,
                        commit,
                        [.. findings.Select(f => UploadedFinding.From(f, snippets.GetValueOrDefault(f)))],
                        [.. sca.Dependencies.Select(UploadedDependency.From)],
                        mergeRequest),
                    ct);

                ScanReport.WriteFindings(output, findings, result.NewFingerprints.ToHashSet(StringComparer.OrdinalIgnoreCase));
                ScanReport.WriteResult(output, result);

                if (!parseResult.GetValue(noGitHubOption) && GitHubContext.Detect(environment) is { } github)
                {
                    if (github.Token is null)
                    {
                        output.WriteLine(
                            "GitHub Actions: set GITHUB_TOKEN on this step (env: GITHUB_TOKEN: ${{ secrets.GITHUB_TOKEN }}) "
                            + "to report the gate as a check run and a pull request comment.");
                    }
                    else
                    {
                        await GitHubReporter.ReportAsync(
                            github, environment.CreateGitHub(github), workspace.RootPath, commit, findings, result, output, error, ct);
                    }
                }

                if (!parseResult.GetValue(noGitLabOption) && GitLabContext.Detect(environment) is { } gitlab)
                {
                    if (gitlab.Token is null)
                    {
                        output.WriteLine(
                            $"GitLab CI: set ${GitLabContext.TokenVariable} (a project access token with the api scope, as a masked CI/CD variable) "
                            + "to report the gate as a commit status and comment on merge requests.");
                    }
                    else
                    {
                        await GitLabReporter.ReportAsync(
                            gitlab, environment.CreateGitLab(gitlab), workspace.RootPath, commit, findings, result, output, error, ct);
                    }
                }

                if (!parseResult.GetValue(noAzureDevOpsOption) && AzureDevOpsContext.Detect(environment) is { } azure)
                {
                    if (azure.Token is null)
                    {
                        output.WriteLine(
                            "Azure Pipelines: map the build token into this step (env: SYSTEM_ACCESSTOKEN: $(System.AccessToken)) "
                            + "to report the gate as a status and comment on pull requests.");
                    }
                    else
                    {
                        await AzureDevOpsReporter.ReportAsync(
                            azure, environment.CreateAzureDevOps(azure), workspace.RootPath, commit, findings, result, output, error, ct);
                    }
                }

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

    /// <summary>
    /// All findings, without C# hardcoded-credential findings on a line where the secrets analyzer
    /// already reported a secret: one leaked value is one issue.
    /// </summary>
    internal static List<Finding> Merge(IEnumerable<Finding> sca, IReadOnlyList<Finding> secrets, IEnumerable<Finding> csharp)
    {
        var secretLines = secrets.Select(f => (f.Location.FilePath, f.Location.StartLine)).ToHashSet();
        return
        [
            .. sca,
            .. secrets,
            .. csharp.Where(f => f.RuleId != CSharpAnalyzer.HardcodedCredentialRuleId || !secretLines.Contains((f.Location.FilePath, f.Location.StartLine))),
        ];
    }

    /// <summary>Findings of the rules the project left on (ADR 0020).</summary>
    internal static List<Finding> Enabled(IEnumerable<Finding> findings, IReadOnlyCollection<string> disabled) =>
        [.. findings.Where(f => RuleCatalog.IsEnabled(f.Kind, f.RuleId, disabled))];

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
