using System.CommandLine;
using Lydius.Analyzers.CSharp;
using Lydius.Analyzers.CSharp.Rules;
using Lydius.Analyzers.ESLint;
using Lydius.Analyzers.Sca;
using Lydius.Analyzers.Secrets;
using Lydius.Analyzers.Trivy;
using Lydius.Analyzers.Go;
using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Java;
using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.TypeScript;
using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.Web;
using Lydius.Analyzers.Web.Rules;
using Lydius.Cli.Coverage;
using Lydius.Cli.Git;
using Lydius.Cli.AzureDevOps;
using Lydius.Cli.GitHub;
using Lydius.Cli.GitLab;
using Lydius.Cli.Output;
using Lydius.Cli.Reporting;
using Lydius.Cli.Server;
using Lydius.Cli.Snippets;
using Lydius.Core.Analysis;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Core.Rules;
using Lydius.Plugins;

namespace Lydius.Cli.Commands;

/// <summary>`lydius scan`: analyze the workspace, upload the results and exit with the server's gate status.</summary>
internal static class ScanCommand
{
    public const string ServerVariable = ServerOptions.ServerVariable;
    public const string TokenVariable = ServerOptions.TokenVariable;

    public static Command Create(CliEnvironment environment)
    {
        var pathOption = new Option<DirectoryInfo>("--path", "-p")
        {
            Description = "Repository root to scan.",
            DefaultValueFactory = _ => new DirectoryInfo(Directory.GetCurrentDirectory()),
        };

        var serverOptions = new ServerOptions();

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

        var mergeRequestTitleOption = new Option<string?>("--merge-request-title")
        {
            Description = $"Title of that merge request. Defaults to ${Revision.MergeRequestTitleVariable}, then the CI's merge request variables.",
        };

        var mergeRequestUrlOption = new Option<string?>("--merge-request-url")
        {
            Description = $"Web URL of that merge request. Defaults to ${Revision.MergeRequestUrlVariable}, then the CI's merge request variables.",
        };

        var excludeOption = new Option<string[]>("--exclude")
        {
            Description = "Glob of paths to skip, relative to --path (repeatable), e.g. \"samples/**\"; added to the exclusions set in the project's settings on the server.",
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

        var pluginsOption = new Option<DirectoryInfo?>("--plugins")
        {
            Description = $"Folder of rule plugins, one subfolder per plugin. Defaults to ${PluginCatalog.PathVariable}, then the plugins that come with the CLI.",
        };

        var coverageOption = new Option<string[]>("--coverage")
        {
            Description = "Coverage report (Cobertura, LCOV or OpenCover) or glob relative to --path, e.g. \"**/TestResults/**/coverage.cobertura.xml\" "
                + "(repeatable; reports are merged). Defaults to the reports with the usual names (coverage.cobertura.xml, lcov.info, …) anywhere in --path.",
            AllowMultipleArgumentsPerToken = true,
        };

        var noCoverageOption = new Option<bool>("--no-coverage")
        {
            Description = "Don't look for coverage reports or upload coverage.",
        };

        var eslintOption = new Option<string[]>("--eslint")
        {
            Description = "ESLint report (eslint --format json or json-with-metadata) or glob relative to --path (repeatable); its messages "
                + "become issues. Defaults to the reports named eslint-report.json or eslint-results.json anywhere in --path.",
            AllowMultipleArgumentsPerToken = true,
        };

        var noESLintOption = new Option<bool>("--no-eslint")
        {
            Description = "Don't look for ESLint reports or read them.",
        };

        var noCompilerOption = new Option<bool>("--no-compiler")
        {
            Description = "Don't report the C# compiler's errors and warnings as issues.",
        };

        var trivyOption = new Option<string[]>("--trivy")
        {
            Description = "Trivy report (trivy image --format json) or glob relative to --path (repeatable); its vulnerabilities become dependency advisories. "
                + "Defaults to the reports named trivy-report.json or trivy-results.json anywhere in --path.",
            AllowMultipleArgumentsPerToken = true,
        };

        var noTrivyOption = new Option<bool>("--no-trivy")
        {
            Description = "Don't look for Trivy reports or read them.",
        };

        var command = new Command("scan", "Scan the repository, upload the results and apply the quality gate.")
        {
            Options =
            {
                pathOption, serverOptions.Server, serverOptions.Token, branchOption, commitOption, mergeRequestOption, targetBranchOption,
                mergeRequestTitleOption, mergeRequestUrlOption,
                excludeOption, solutionOption, pluginsOption, coverageOption, noCoverageOption, eslintOption, noESLintOption,
                trivyOption, noTrivyOption, noCompilerOption,
                noGitHubOption, noGitLabOption, noAzureDevOpsOption, noSnippetsOption,
            },
        };

        var revisionOptions = new RevisionOptions(
            branchOption, commitOption, mergeRequestOption, targetBranchOption, mergeRequestTitleOption, mergeRequestUrlOption);

        var scanOptions = new ScanOptions(
            pathOption, serverOptions, revisionOptions, excludeOption, noESLintOption, eslintOption, noTrivyOption, trivyOption,
            pluginsOption, solutionOption, noCompilerOption, noSnippetsOption, coverageOption, noCoverageOption, noGitHubOption, noGitLabOption, noAzureDevOpsOption);
        SetScanAction(environment, command, scanOptions);

        return command;
    }

    private static void SetScanAction(CliEnvironment environment, Command command, ScanOptions options) =>
        command.SetAction((parseResult, ct) => RunAsync(parseResult, environment, options, ct));

    private static async Task<int> RunAsync(ParseResult parseResult, CliEnvironment environment, ScanOptions options, CancellationToken ct)
    {
        var output = parseResult.InvocationConfiguration.Output;
        var error = parseResult.InvocationConfiguration.Error;
        var directory = parseResult.GetRequiredValue(options.Path);

        if (!directory.Exists)
        {
            await error.WriteLineAsync($"Directory not found: {directory.FullName}".AsMemory(), ct);
            return ExitCodes.Error;
        }

        if (options.Server.Resolve(parseResult, environment, error) is not var (server, token))
        {
            return ExitCodes.Error;
        }

        if (await ResolveRevisionAsync(parseResult, environment, directory, options.Revision, error, ct) is not var (branch, commit, mergeRequest))
        {
            return ExitCodes.Error;
        }

        var workspace = new Workspace(directory.FullName);
        var context = new ScanContext(
            workspace,
            parseResult.GetValue(options.Exclude) ?? [],
            environment.CreateServer(server, token),
            branch,
            commit,
            mergeRequest,
            output,
            error);
        await output.WriteLineAsync(Headline(workspace, branch, commit, mergeRequest).AsMemory(), ct);

        try
        {
            return await ExecuteScanAsync(parseResult, environment, options, context, ct);
        }
        catch (LydiusServerException ex)
        {
            await error.WriteLineAsync($"error: {ex.Message}".AsMemory(), ct);
            return ExitCodes.Error;
        }
    }

    private static async Task<int> ExecuteScanAsync(
        ParseResult parseResult, CliEnvironment environment, ScanOptions options, ScanContext context, CancellationToken ct)
    {
        var projectRules = await context.Server.GetProjectRulesAsync(ct);

        // The project's exclusions add to --exclude (ADR 0060). Coverage reports are still looked for under the
        // project's excluded paths (tests/** often holds them), so the search only skips --exclude.
        var analyzerOptions = new AnalyzerOptions { Exclude = [.. context.Excluded, .. projectRules.AnalysisExclusions ?? []] };
        var coverageOptions = new CoverageOptions(
            new AnalyzerOptions { Exclude = context.Excluded },
            new PathExclusions(projectRules.CoverageExclusions));

        var eslintReports = parseResult.GetValue(options.NoESLint)
            ? []
            : FindESLintReports(context.Workspace, coverageOptions.ReportSearch, parseResult.GetValue(options.ESLint) ?? [], context.Error);

        var trivyReports = parseResult.GetValue(options.NoTrivy)
            ? []
            : FindReports("--trivy", context.Workspace, coverageOptions.ReportSearch, parseResult.GetValue(options.Trivy) ?? [], TrivyAnalyzer.WellKnownNames, context.Error);

        var catalog = PluginCatalog.Read(PluginsPath(parseResult.GetValue(options.Plugins), environment));
        WriteProjectRules(context.Output, catalog, projectRules);
        ScanReport.WritePlugins(context.Output, context.Error, catalog);

        var (sca, findings, snippets, architectureMetrics) = await AnalyzeAsync(
            context,
            new AnalysisInputs(
                analyzerOptions,
                catalog,
                projectRules,
                parseResult.GetValue(options.Solution),
                CompilerDiagnostics: !parseResult.GetValue(options.NoCompiler),
                ESLintReports: eslintReports,
                TrivyReports: trivyReports,
                CollectSnippets: !parseResult.GetValue(options.NoSnippets)),
            ct);

        var coverage = await CollectCoverageAsync(parseResult, options, context, analyzerOptions, coverageOptions, ct);

        var result = await context.Server.UploadAnalysisAsync(
            new AnalysisUploadRequest(
                context.Branch,
                context.Commit,
                [.. findings.Select(f => UploadedFinding.From(f, snippets.GetValueOrDefault(f)))],
                [.. sca.Dependencies.Select(UploadedDependency.From)],
                context.MergeRequest,
                coverage,
                architectureMetrics),
            ct);

        if (!parseResult.GetValue(options.NoSnippets) && result.FixedCode is { Count: > 0 } fixedCode)
        {
            await UploadFixesAsync(context, catalog, projectRules, result.AnalysisId, fixedCode, findings, ct);
        }

        ScanReport.WriteFindings(context.Output, findings, result.NewFingerprints.ToHashSet(StringComparer.OrdinalIgnoreCase));
        ScanReport.WriteResult(context.Output, result);

        var reportTo = new CiReporting(
            GitHub: !parseResult.GetValue(options.NoGitHub),
            GitLab: !parseResult.GetValue(options.NoGitLab),
            AzureDevOps: !parseResult.GetValue(options.NoAzureDevOps));
        await ReportToCiAsync(
            reportTo,
            environment,
            new CiReport(context.Workspace.RootPath, context.Commit, findings, result, context.Output, context.Error),
            ct);

        return result.Gate == GateStatus.Passed ? ExitCodes.Success : ExitCodes.GateFailed;
    }

    private sealed record ScanOptions(
        Option<DirectoryInfo> Path,
        ServerOptions Server,
        RevisionOptions Revision,
        Option<string[]> Exclude,
        Option<bool> NoESLint,
        Option<string[]> ESLint,
        Option<bool> NoTrivy,
        Option<string[]> Trivy,
        Option<DirectoryInfo?> Plugins,
        Option<string?> Solution,
        Option<bool> NoCompiler,
        Option<bool> NoSnippets,
        Option<string[]> Coverage,
        Option<bool> NoCoverage,
        Option<bool> NoGitHub,
        Option<bool> NoGitLab,
        Option<bool> NoAzureDevOps);

    private sealed record ScanContext(
        Workspace Workspace,
        string[] Excluded,
        ILydiusServer Server,
        string Branch,
        string Commit,
        MergeRequestRef? MergeRequest,
        TextWriter Output,
        TextWriter Error);

    /// <summary>The coverage to upload, unless <c>--no-coverage</c> (ADR 0051).</summary>
    private static async Task<UploadedCoverage?> CollectCoverageAsync(
        ParseResult parseResult,
        ScanOptions options,
        ScanContext context,
        AnalyzerOptions analyzerOptions,
        CoverageOptions coverageOptions,
        CancellationToken ct)
    {
        if (parseResult.GetValue(options.NoCoverage))
        {
            return null;
        }

        return await CoverageCollector.CollectAsync(
            new CoverageRequest(
                context.Workspace,
                analyzerOptions,
                coverageOptions,
                parseResult.GetValue(options.Coverage) ?? [],
                context.Branch,
                context.MergeRequest),
            context.Server,
            context.Output,
            context.Error,
            ct);
    }

    /// <summary>
    /// The ESLint reports to read (ADR 0064): those <c>--eslint</c> names, or the well-known ones in the repository. Like
    /// coverage reports, they are looked for under the project's excluded paths too; only <c>--exclude</c> skips them.
    /// </summary>
    internal static IReadOnlyList<string> FindESLintReports(Workspace workspace, AnalyzerOptions search, IReadOnlyList<string> patterns, TextWriter error) =>
        FindReports("--eslint", workspace, search, patterns, ESLintAnalyzer.WellKnownNames, error);

    /// <summary>The reports an option names (files or globs), or, without any, those with the tool's usual names in the repository.</summary>
    internal static IReadOnlyList<string> FindReports(
        string option, Workspace workspace, AnalyzerOptions search, IReadOnlyList<string> patterns, IReadOnlySet<string> wellKnownNames, TextWriter error)
    {
        if (patterns.Count == 0)
        {
            return ReportFiles.Discover(workspace, search, wellKnownNames);
        }

        var reports = ReportFiles.Find(workspace, patterns, out var unmatched);
        foreach (var pattern in unmatched)
        {
            error.WriteLine($"warning: {option} {pattern} matched no file.");
        }

        return reports;
    }

    /// <summary>The options naming the revision scanned and its merge request.</summary>
    private sealed record RevisionOptions(
        Option<string?> Branch,
        Option<string?> Commit,
        Option<string?> MergeRequest,
        Option<string?> TargetBranch,
        Option<string?> MergeRequestTitle,
        Option<string?> MergeRequestUrl);

    /// <summary>The branch, commit and merge request scanned; null, with the error written, when one cannot be determined.</summary>
    private static async Task<(string Branch, string Commit, MergeRequestRef? MergeRequest)?> ResolveRevisionAsync(
        ParseResult parseResult, CliEnvironment environment, DirectoryInfo directory, RevisionOptions options, TextWriter error, CancellationToken ct)
    {
        var (branch, commit) = await Revision.ResolveAsync(
            parseResult.GetValue(options.Branch), parseResult.GetValue(options.Commit), environment, directory.FullName, ct);
        if (branch is null || commit is null)
        {
            await error.WriteLineAsync(("error: could not determine the "
                + (branch is null ? "branch" : "commit")
                + ". Run inside a git checkout on a branch, or pass --branch and --commit.").AsMemory(), ct);
            return null;
        }

        var (mergeRequest, mergeRequestError) = Revision.ResolveMergeRequest(
            parseResult.GetValue(options.MergeRequest),
            parseResult.GetValue(options.TargetBranch),
            parseResult.GetValue(options.MergeRequestTitle),
            parseResult.GetValue(options.MergeRequestUrl),
            environment,
            branch);
        if (mergeRequestError is not null)
        {
            await error.WriteLineAsync($"error: {mergeRequestError}".AsMemory(), ct);
            return null;
        }

        return (branch, commit, mergeRequest);
    }

    private static string Headline(Workspace workspace, string branch, string commit, MergeRequestRef? mergeRequest)
    {
        var shortCommit = commit.Length > 7 ? commit[..7] : commit;
        var target = mergeRequest is null ? string.Empty : $" for merge request {mergeRequest.Id} into {mergeRequest.TargetBranch}";
        return $"Scanning {workspace.RootPath} ({branch} @ {shortCommit}){target}";
    }

    /// <summary>
    /// Says which rules the project turned off, which severities the server changed and which paths the project leaves out
    /// (ADR 0020, 0048, 0060).
    /// </summary>
    private static void WriteProjectRules(TextWriter output, PluginCatalog catalog, ProjectRulesResponse projectRules)
    {
        if (projectRules.AnalysisExclusions is { Count: > 0 } analysisExclusions)
        {
            output.WriteLine($"Paths excluded from analysis for this project: {string.Join(", ", analysisExclusions)}");
        }

        if (projectRules.CoverageExclusions is { Count: > 0 } coverageExclusions)
        {
            output.WriteLine($"Paths excluded from coverage for this project: {string.Join(", ", coverageExclusions)}");
        }

        // Many rules are off unless a project turns them on: those are no news, so only their number is told.
        var offByDefault = catalog.Plugins.SelectMany(p => p.Rules).Where(r => !r.EnabledByDefault).Select(r => r.Id).ToHashSet(StringComparer.Ordinal);
        var disabled = projectRules.DisabledRules.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToLookup(offByDefault.Contains);
        if (disabled[false].Any())
        {
            output.WriteLine($"Rules turned off for this project: {string.Join(", ", disabled[false])}");
        }

        if (disabled[true].Any())
        {
            output.WriteLine($"Optional rules not turned on for this project: {disabled[true].Count()}");
        }

        if (projectRules.SeverityOverrides is { Count: > 0 } severities)
        {
            output.WriteLine("Rule severities changed on the server: "
                + string.Join(", ", severities.OrderBy(s => s.Key, StringComparer.Ordinal).Select(s => $"{s.Key} → {s.Value}")));
        }
    }

    /// <summary>The plugins folder: <c>--plugins</c>, then <c>$LYDIUS_PLUGINS</c>, then the plugins that come with the CLI.</summary>
    private static string PluginsPath(DirectoryInfo? option, CliEnvironment environment) =>
        option?.FullName ?? environment.Get(PluginCatalog.PathVariable) ?? PluginCatalog.DefaultPath;

    /// <summary>Which CI the gate is reported to, when the scan runs in it (each has a <c>--no-…</c> option).</summary>
    private sealed record CiReporting(bool GitHub, bool GitLab, bool AzureDevOps);

    /// <summary>Reports the gate to the CI the scan runs in: a check run, commit status or pull request status, and comments.</summary>
    private static async Task ReportToCiAsync(CiReporting reportTo, CliEnvironment environment, CiReport report, CancellationToken ct)
    {
        var output = report.Output;
        if (reportTo.GitHub && GitHubContext.Detect(environment) is { } github)
        {
            if (github.Token is null)
            {
                await output.WriteLineAsync(
                    ("GitHub Actions: set GITHUB_TOKEN on this step (env: GITHUB_TOKEN: ${{ secrets.GITHUB_TOKEN }}) "
                    + "to report the gate as a check run and a pull request comment.").AsMemory(),
                    ct);
            }
            else
            {
                await GitHubReporter.ReportAsync(github, environment.CreateGitHub(github), report, ct);
            }
        }

        if (reportTo.GitLab && GitLabContext.Detect(environment) is { } gitlab)
        {
            if (gitlab.Token is null)
            {
                await output.WriteLineAsync(
                    ($"GitLab CI: set ${GitLabContext.TokenVariable} (a project access token with the api scope, as a masked CI/CD variable) "
                    + "to report the gate as a commit status and comment on merge requests.").AsMemory(),
                    ct);
            }
            else
            {
                await GitLabReporter.ReportAsync(gitlab, environment.CreateGitLab(gitlab), report, ct);
            }
        }

        if (reportTo.AzureDevOps && AzureDevOpsContext.Detect(environment) is { } azure)
        {
            if (azure.Token is null)
            {
                await output.WriteLineAsync(
                    ("Azure Pipelines: map the build token into this step (env: SYSTEM_ACCESSTOKEN: $(System.AccessToken)) "
                    + "to report the gate as a status and comment on pull requests.").AsMemory(),
                    ct);
            }
            else
            {
                await AzureDevOpsReporter.ReportAsync(azure, environment.CreateAzureDevOps(azure), report, ct);
            }
        }
    }

    /// <summary>What the analyzers run with.</summary>
    private sealed record AnalysisInputs(
        AnalyzerOptions Options,
        PluginCatalog Catalog,
        ProjectRulesResponse ProjectRules,
        string? Solution,
        bool CompilerDiagnostics,
        IReadOnlyList<string> ESLintReports,
        IReadOnlyList<string> TrivyReports,
        bool CollectSnippets);

    /// <summary>
    /// Loads the plugins, runs every analyzer and collects the snippets, then unloads the plugins: nothing of theirs
    /// outlives this method, so the runtime can free them before the upload.
    /// </summary>
    private static async Task<(
        ScaResult Sca,
        List<Finding> Findings,
        IReadOnlyDictionary<Finding, CodeSnippet> Snippets,
        UploadedArchitectureMetrics? ArchitectureMetrics)> AnalyzeAsync(ScanContext context, AnalysisInputs inputs, CancellationToken ct)
    {
        var (options, catalog, projectRules, solution, compilerDiagnostics, eslintReports, trivyReports, collectSnippets) = inputs;
        var (workspace, lydius, output, error) = (context.Workspace, context.Server, context.Output, context.Error);
        var disabled = projectRules.DisabledRules.ToHashSet(StringComparer.Ordinal);
        using var plugins = LoadedPlugins.Load(catalog);
        RuleParameters ParametersOf(RuleDefinition rule) => new(rule.Parameters, projectRules.RuleSettings?.For(rule.Id));
        IReadOnlyList<T> CreateEnabled<T>()
            where T : class => plugins.CreateRules<T>(ParametersOf, rule => !disabled.Contains(rule.Id));

        var sca = await new ScaAnalyzer(lydius).ScanAsync(workspace, options, ct);
        ScanReport.WriteProblems(error, sca.Problems);
        ScanReport.WriteDependencies(output, sca);

        // Every secret rule runs, even ones the project turned off: they also mask secrets in snippets.
        var secretRules = plugins.CreateRules<ISecretRule>(ParametersOf);
        var secrets = await new SecretsAnalyzer(secretRules).ScanAsync(workspace, options, ct);
        ScanReport.WriteProblems(error, secrets.Problems);
        ScanReport.WriteSecretsScan(output, secrets);

        var csharp = await new CSharpAnalyzer(CreateEnabled<ICSharpRule>(), solution, compilerDiagnostics).ScanAsync(workspace, options, ct);
        ScanReport.WriteProblems(error, csharp.Problems);
        ScanReport.WriteCSharpScan(output, csharp);

        var typescript = await new TypeScriptAnalyzer(CreateEnabled<ITypeScriptRule>()).ScanAsync(workspace, options, ct);
        ScanReport.WriteProblems(error, typescript.Problems);
        ScanReport.WriteTypeScriptScan(output, typescript);

        var java = await new JavaAnalyzer(CreateEnabled<IJavaRule>()).ScanAsync(workspace, options, ct);
        ScanReport.WriteProblems(error, java.Problems);
        ScanReport.WriteJavaScan(output, java);

        var go = await new GoAnalyzer(CreateEnabled<IGoRule>()).ScanAsync(workspace, options, ct);
        ScanReport.WriteProblems(error, go.Problems);
        ScanReport.WriteGoScan(output, go);

        var web = await new WebAnalyzer(CreateEnabled<IHtmlRule>(), CreateEnabled<ICssRule>())
            .ScanAsync(workspace, options, ct);
        ScanReport.WriteProblems(error, web.Problems);
        ScanReport.WriteWebScan(output, web);

        var eslint = await new ESLintAnalyzer(eslintReports).ScanAsync(workspace, options, ct);
        ScanReport.WriteProblems(error, eslint.Problems.Select(p => $"ESLint report {p}"));
        ScanReport.WriteESLintScan(output, eslint);

        var trivy = await new TrivyAnalyzer(trivyReports).ScanAsync(workspace, options, ct);
        ScanReport.WriteProblems(error, trivy.Problems.Select(p => $"Trivy report {p}"));
        ScanReport.WriteTrivyScan(output, trivy);

        var findings = WithSeverities(
            Merge(
                Enabled([.. sca.Findings, .. trivy.Findings], disabled),
                Enabled(secrets.Findings, disabled),
                Enabled([.. csharp.Findings, .. typescript.Findings, .. java.Findings, .. go.Findings, .. web.Findings, .. eslint.Findings], disabled)),
            projectRules.SeverityOverrides);
        IReadOnlyDictionary<Finding, CodeSnippet> snippets = new Dictionary<Finding, CodeSnippet>();
        if (collectSnippets && secretRules.Count == 0)
        {
            await error.WriteLineAsync("warning: no secret rules are loaded, so code snippets could not be masked and are not uploaded.".AsMemory(), ct);
        }
        else if (collectSnippets)
        {
            snippets = await SnippetCollector.CollectAsync(workspace.RootPath, findings, secretRules, ct);
        }

        var architectureMetrics = UploadedArchitectureMetrics.Merge(csharp.ArchitectureMetrics, typescript.ArchitectureMetrics);
        return (sca, findings, snippets, architectureMetrics);
    }

    /// <summary>
    /// Finds where the code of each fixed finding is now and uploads it, so the dashboard can show the fix (ADR 0041).
    /// The secret rules mask that code, so the plugins are loaded again for it. The analysis is already stored: a
    /// failure here is a warning, not a failed scan.
    /// </summary>
    private static async Task UploadFixesAsync(
        ScanContext context,
        PluginCatalog catalog,
        ProjectRulesResponse projectRules,
        Guid analysisId,
        IReadOnlyList<FixedFindingCode> fixedCode,
        IReadOnlyList<Finding> findings,
        CancellationToken ct)
    {
        var (lydius, rootPath, output, error) = (context.Server, context.Workspace.RootPath, context.Output, context.Error);
        using var plugins = LoadedPlugins.Load(catalog);
        var secretRules = plugins.CreateRules<ISecretRule>(rule => new(rule.Parameters, projectRules.RuleSettings?.For(rule.Id)));
        if (secretRules.Count == 0)
        {
            return; // The analysis already warned that code cannot be masked without them.
        }

        var fixes = await SnippetCollector.CollectFixesAsync(rootPath, fixedCode, findings, secretRules, ct);
        if (fixes.Count == 0)
        {
            return;
        }

        try
        {
            await lydius.UploadFixesAsync(analysisId, new FixesUploadRequest(fixes), ct);
            await output.WriteLineAsync($"Uploaded the code that fixed {fixes.Count} issue(s).".AsMemory(), ct);
        }
        catch (LydiusServerException ex)
        {
            await error.WriteLineAsync($"warning: could not upload the code that fixed issues: {ex.Message}".AsMemory(), ct);
        }
    }

    /// <summary>
    /// All findings, without hard-coded credential findings (C#, TypeScript, Java, Go) on a line where the secrets analyzer
    /// already reported a secret: one leaked value is one issue.
    /// </summary>
    internal static List<Finding> Merge(IEnumerable<Finding> sca, IReadOnlyList<Finding> secrets, IEnumerable<Finding> sast)
    {
        var secretLines = secrets.Select(f => (f.Location.FilePath, f.Location.StartLine)).ToHashSet();
        return
        [
            .. sca,
            .. secrets,
            .. sast.Where(f => !SnippetCollector.CredentialRuleIds.Contains(f.RuleId) || !secretLines.Contains((f.Location.FilePath, f.Location.StartLine))),
        ];
    }

    /// <summary>
    /// The findings with the severities the server gave their rules (ADR 0048), before snippets are collected for them, so
    /// the log, the CI reports and the upload agree with the dashboard.
    /// </summary>
    internal static List<Finding> WithSeverities(List<Finding> findings, SeverityOverrides? overrides) =>
        overrides is not { Count: > 0 }
            ? findings
            : [.. findings.Select(f => f with { Severity = overrides.Apply(f.Kind, f.RuleId, f.Severity) })];

    /// <summary>Findings of the rules the project left on (ADR 0020).</summary>
    internal static List<Finding> Enabled(IEnumerable<Finding> findings, IReadOnlyCollection<string> disabled) =>
        [.. findings.Where(f => RuleCatalog.IsEnabled(f.Kind, f.RuleId, disabled))];
}
