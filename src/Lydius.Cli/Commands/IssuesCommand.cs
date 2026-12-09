using System.CommandLine;
using System.Globalization;
using System.Text.Json;
using Lydius.Cli.Server;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;

namespace Lydius.Cli.Commands;

/// <summary>
/// `lydius issues`: the open issues of the token's project, from its latest analysis of a branch, and
/// `lydius issues show &lt;id&gt;`: one issue with its code. For people and tools that fix them (ADR 0030).
/// </summary>
internal static class IssuesCommand
{
    public const int DefaultLimit = 50;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public static Command Create(CliEnvironment environment)
    {
        var serverOptions = new ServerOptions();

        var branchOption = new Option<string?>("--branch", "-b")
        {
            Description = "Branch whose latest analysis to read. Defaults to the project's main branch.",
        };

        var severityOption = new Option<Severity[]>("--severity")
        {
            Description = "Only these severities (repeatable): Info, Low, Medium, High, Critical.",
            AllowMultipleArgumentsPerToken = true,
        };

        var kindOption = new Option<FindingKind[]>("--kind")
        {
            Description = "Only these kinds (repeatable): Sast, Sca, Secret.",
            AllowMultipleArgumentsPerToken = true,
        };

        var ruleOption = new Option<string?>("--rule")
        {
            Description = "Only this rule, e.g. csharp/sql-injection.",
        };

        var pathOption = new Option<string?>("--path")
        {
            Description = "Only files under this path, relative to the scanned directory, e.g. src/Api/.",
        };

        var newOnlyOption = new Option<bool>("--new-only")
        {
            Description = "Only issues the analysis reported as new.",
        };

        var limitOption = new Option<int>("--limit", "-n")
        {
            Description = $"Most issues to list (default {DefaultLimit}).",
            DefaultValueFactory = _ => DefaultLimit,
            Validators =
            {
                result =>
                {
                    if (result.GetValueOrDefault<int>() < 1)
                    {
                        result.AddError("--limit must be at least 1.");
                    }
                },
            },
        };

        var jsonOption = new Option<bool>("--json")
        {
            Description = "Print JSON instead of text.",
        };

        var idArgument = new Argument<long>("id")
        {
            Description = "The issue's id, as `lydius issues` lists it.",
        };

        var show = new Command("show", "Show one issue with the code around it.")
        {
            Arguments = { idArgument },
            Options = { serverOptions.Server, serverOptions.Token, jsonOption },
        };

        show.SetAction((parseResult, ct) => ShowAsync(parseResult, environment, serverOptions, idArgument, jsonOption, ct));

        var command = new Command("issues", "List the open issues of the token's project, from the latest analysis of a branch.")
        {
            Options =
            {
                serverOptions.Server, serverOptions.Token, branchOption, severityOption, kindOption, ruleOption, pathOption,
                newOnlyOption, limitOption, jsonOption,
            },
            Subcommands = { show },
        };

        command.SetAction(async (parseResult, ct) =>
        {
            var output = parseResult.InvocationConfiguration.Output;
            var error = parseResult.InvocationConfiguration.Error;
            if (serverOptions.Resolve(parseResult, environment, error) is not var (server, token))
            {
                return ExitCodes.Error;
            }

            var limit = parseResult.GetValue(limitOption);
            var query = new IssueListQuery(
                parseResult.GetValue(branchOption),
                parseResult.GetValue(severityOption),
                parseResult.GetValue(kindOption),
                parseResult.GetValue(ruleOption),
                parseResult.GetValue(pathOption),
                parseResult.GetValue(newOnlyOption),
                Page: 1,
                PageSize: Math.Min(limit, ProjectIssuesResponse.MaxPageSize));

            try
            {
                var issues = await ListAsync(environment.CreateServer(server, token), query, limit, ct);
                if (parseResult.GetValue(jsonOption))
                {
                    await output.WriteLineAsync(JsonSerializer.Serialize(issues, Json).AsMemory(), ct);
                }
                else
                {
                    WriteList(output, issues);
                }

                return ExitCodes.Success;
            }
            catch (LydiusServerException ex)
            {
                await error.WriteLineAsync($"error: {ex.Message}".AsMemory(), ct);
                return ExitCodes.Error;
            }
        });

        return command;
    }

    private static async Task<int> ShowAsync(
        ParseResult parseResult, CliEnvironment environment, ServerOptions serverOptions, Argument<long> idArgument, Option<bool> jsonOption, CancellationToken ct)
    {
        var output = parseResult.InvocationConfiguration.Output;
        var error = parseResult.InvocationConfiguration.Error;
        if (serverOptions.Resolve(parseResult, environment, error) is not var (server, token))
        {
            return ExitCodes.Error;
        }

        try
        {
            var detail = await environment.CreateServer(server, token).GetIssueAsync(parseResult.GetValue(idArgument), ct);
            if (parseResult.GetValue(jsonOption))
            {
                await output.WriteLineAsync(JsonSerializer.Serialize(detail, Json).AsMemory(), ct);
            }
            else
            {
                WriteDetail(output, detail);
            }

            return ExitCodes.Success;
        }
        catch (LydiusServerException ex)
        {
            await error.WriteLineAsync($"error: {ex.Message}".AsMemory(), ct);
            return ExitCodes.Error;
        }
    }

    /// <summary>Reads pages until <paramref name="limit"/> issues or the last page; one response with all of them.</summary>
    internal static async Task<ProjectIssuesResponse> ListAsync(ILydiusServer server, IssueListQuery query, int limit, CancellationToken ct)
    {
        var first = await server.GetIssuesAsync(query, ct);
        var items = new List<ProjectIssue>(first.Items);
        var page = first;
        while (items.Count < limit && items.Count < first.Total && page.Items.Count > 0)
        {
            page = await server.GetIssuesAsync(query with { Page = page.Page + 1 }, ct);
            items.AddRange(page.Items);
        }

        return first with { Items = [.. items.Take(limit)], Page = 1, PageSize = Math.Min(limit, items.Count) };
    }

    internal static void WriteList(TextWriter output, ProjectIssuesResponse issues)
    {
        var analysis = issues.Analysis;
        output.WriteLine(
            $"{issues.Total} open issue(s) on {analysis.Branch} @ {Short(analysis.CommitSha)}"
            + (analysis.MergeRequestId is null ? string.Empty : $" (merge request {analysis.MergeRequestId})")
            + $", analyzed {analysis.CreatedAt.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)} UTC,"
            + $" quality gate {analysis.Gate.ToString().ToLowerInvariant()}.");
        output.WriteLine(analysis.Url.AbsoluteUri);

        if (issues.Items.Count == 0)
        {
            return;
        }

        output.WriteLine();
        foreach (var issue in issues.Items)
        {
            output.WriteLine(
                $"{issue.Id,8}  {issue.Severity,-8}  {issue.RuleId}  {Location(issue)}{(issue.IsNew ? "  (new)" : string.Empty)}");
            output.WriteLine($"{string.Empty,8}  {OneLine(issue.Message)}");
        }

        if (issues.Items.Count < issues.Total)
        {
            output.WriteLine();
            output.WriteLine($"Showing {issues.Items.Count} of {issues.Total}. Use --limit or the filters to see the others.");
        }

        output.WriteLine();
        output.WriteLine("Details and code: lydius issues show <id>");
    }

    internal static void WriteDetail(TextWriter output, ProjectIssueDetail detail)
    {
        var issue = detail.Issue;
        output.WriteLine($"Issue {issue.Id}: {issue.Severity} {issue.Kind} · {issue.RuleId}{(issue.IsNew ? " (new)" : string.Empty)}");
        output.WriteLine($"Location: {Location(issue)}");
        output.WriteLine($"Analysis: {detail.Analysis.Branch} @ {Short(detail.Analysis.CommitSha)}");
        output.WriteLine($"Fingerprint: {issue.Fingerprint}");
        output.WriteLine();
        output.WriteLine(issue.Message);

        if (detail.Snippet is { } snippet)
        {
            WriteSnippet(output, issue, snippet);
        }

        if (detail.Complexity is { } complexity)
        {
            WriteComplexity(output, complexity);
        }

        if (detail.DependencyPaths.Count > 0)
        {
            output.WriteLine();
            output.WriteLine("How the package gets in:");
            foreach (var path in detail.DependencyPaths)
            {
                output.WriteLine($"  {string.Join(" > ", path)}");
            }
        }

        output.WriteLine();
        if (issue.HelpUri is not null)
        {
            output.WriteLine($"Rule: {issue.HelpUri}");
        }

        output.WriteLine($"Dashboard: {detail.Url.AbsoluteUri}");
    }

    private static void WriteSnippet(TextWriter output, ProjectIssue issue, CodeSnippet snippet)
    {
        output.WriteLine();
        var lines = snippet.Text.Split('\n');
        var width = (snippet.StartLine + lines.Length).ToString(CultureInfo.InvariantCulture).Length;
        var last = issue.EndLine ?? issue.Line;
        for (var i = 0; i < lines.Length; i++)
        {
            var number = snippet.StartLine + i;
            var marker = number >= issue.Line && number <= last ? '>' : ' ';
            output.WriteLine($"{marker} {number.ToString(CultureInfo.InvariantCulture).PadLeft(width)} | {lines[i].TrimEnd('\r')}");
        }
    }

    private static void WriteComplexity(TextWriter output, ComplexityBreakdown complexity)
    {
        output.WriteLine();
        var hasWeights = complexity.Points.Any(p => p.Weight != 1);
        var parts = complexity.Points
            .GroupBy(p => p.Kind, StringComparer.Ordinal)
            .OrderByDescending(g => g.Sum(p => p.Weight))
            .ThenBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => hasWeights ? $"{g.Count()} {g.Key} (+{g.Sum(p => p.Weight)})" : $"{g.Count()} {g.Key}")
            .ToList();
        if (complexity.Base > 0)
        {
            parts.Insert(0, $"{complexity.Base} base");
        }

        var prefix = string.Equals(complexity.Calculation, "Cognitive", StringComparison.OrdinalIgnoreCase)
            ? "Cognitive complexity"
            : "Complexity";
        output.WriteLine($"{prefix}: {complexity.Complexity} (max {complexity.Maximum}) = {string.Join(" + ", parts)}");
    }

    private static string Location(ProjectIssue issue) => issue switch
    {
        { Line: null } => issue.FilePath,
        { EndLine: { } end } when end > issue.Line => $"{issue.FilePath}:{issue.Line}-{end}",
        _ => $"{issue.FilePath}:{issue.Line}",
    };

    private static string OneLine(string text)
    {
        var line = text.ReplaceLineEndings(" ");
        return line.Length > 200 ? line[..199] + "…" : line;
    }

    private static string Short(string sha) => sha.Length > 7 ? sha[..7] : sha;
}
