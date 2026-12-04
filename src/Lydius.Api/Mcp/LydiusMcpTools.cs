using System.ComponentModel;
using Lydius.Api.Endpoints;
using Lydius.Api.Issues;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace Lydius.Api.Mcp;

/// <summary>A project an assistant can read, with its main branch's latest result.</summary>
/// <param name="OpenIssues">Open issues on the main branch; null before its first analysis.</param>
public sealed record McpProject(Guid Id, string Name, string? RepoUrl, string MainBranch, GateStatus? Gate, DateTimeOffset? LastAnalyzedAt, int? OpenIssues);

/// <summary>
/// The tools of <c>/mcp</c> (ADR 0031): reads over the same query as the project token endpoints
/// (<see cref="IssueQueryService"/>), and dismissing and reopening issues as the token's user (ADR 0032). Every
/// signed-in user may read and triage every project (ADR 0015), so a personal access token does too; the endpoint's
/// authorization has already checked it.
/// </summary>
[McpServerToolType]
internal sealed class LydiusMcpTools(
    LydiusDbContext db, IssueQueryService issues, IssueDismissals dismissals, IHttpContextAccessor http, IConfiguration configuration)
{
    [McpServerTool(Name = "list_projects", Title = "List projects", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Lists the projects Lydius analyzes, with the quality gate and number of open issues of each one's main branch.")]
    public async Task<IReadOnlyList<McpProject>> ListProjectsAsync(CancellationToken ct)
    {
        var projects = await db.Projects
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.RepoUrl,
                p.MainBranch,
                Latest = db.Analyses
                    .Where(a => a.Branch!.ProjectId == p.Id && a.Branch.Name == p.MainBranch)
                    .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
                    .Select(a => new { a.GateStatus, a.CreatedAt })
                    .FirstOrDefault(),
            })
            .ToListAsync(ct);

        var result = new List<McpProject>(projects.Count);
        foreach (var p in projects)
        {
            var open = p.Latest is null
                ? null
                : (await issues.ListAsync(p.Id, new IssueQuery(PageSize: 1), DashboardUrl, ct))?.Total;
            result.Add(new McpProject(p.Id, p.Name, p.RepoUrl, p.MainBranch, p.Latest?.GateStatus, p.Latest?.CreatedAt, open));
        }

        return result;
    }

    [McpServerTool(Name = "list_issues", Title = "List open issues", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description(
        "Lists the open issues of a project's branch (its main branch by default): the findings of the branch's latest "
        + "analysis, new first, then most severe, leaving out issues dismissed as false positive or won't fix. Each has an "
        + "id for get_issue, a rule, a file path relative to the scanned directory and a line. Page through with page and pageSize.")]
    public async Task<ProjectIssuesResponse> ListIssuesAsync(
        [Description("The project's name or id, as list_projects gives it.")] string project,
        [Description("Branch whose latest analysis to read; the project's main branch when left out.")] string? branch = null,
        [Description("Only these severities: Info, Low, Medium, High, Critical.")] Severity[]? severity = null,
        [Description("Only these kinds: Sast (code rules), Sca (vulnerable dependencies), Secret (hard-coded secrets).")] FindingKind[]? kind = null,
        [Description("Only this rule, e.g. csharp/sql-injection.")] string? ruleId = null,
        [Description("Only files whose path starts with this, e.g. src/Api/.")] string? path = null,
        [Description("Only issues the analysis reported as new.")] bool newOnly = false,
        [Description("Page number, from 1.")] int page = 1,
        [Description("Issues per page, at most 200.")] int pageSize = ProjectIssuesResponse.DefaultPageSize,
        CancellationToken ct = default)
    {
        var projectId = await ResolveAsync(project, ct);
        var query = new IssueQuery(branch, severity, kind, ruleId, path, newOnly, page, pageSize);
        return await issues.ListAsync(projectId, query, DashboardUrl, ct)
            ?? throw new McpException(string.IsNullOrWhiteSpace(branch)
                ? $"The main branch of {project} has no analysis yet."
                : $"Branch '{branch}' of {project} has no analysis yet.");
    }

    [McpServerTool(Name = "get_issue", Title = "Get an issue", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description(
        "Gets one issue with the code around it (secrets masked), its rule's documentation link, for a vulnerable "
        + "dependency how the package gets into the project, and its dismissal if it was dismissed.")]
    public async Task<ProjectIssueDetail> GetIssueAsync(
        [Description("The project's name or id.")] string project,
        [Description("The issue's id, as list_issues gives it.")] long id,
        CancellationToken ct = default)
    {
        var projectId = await ResolveAsync(project, ct);
        return await issues.GetAsync(projectId, id, DashboardUrl, ct)
            ?? throw new McpException($"{project} has no issue {id}.");
    }

    [McpServerTool(Name = "dismiss_issue", Title = "Dismiss an issue", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description(
        "Dismisses an issue on every branch of the project: as a false positive (the rule is wrong here) or won't fix (a real "
        + "issue the team accepts). A dismissed issue is left out of list_issues, of every analysis's issue counts and of the "
        + "quality gate; it can be reopened with reopen_issue. Dismiss only when you are sure, and say why in comment: fix "
        + "issues rather than dismiss them, and ask the user before dismissing one they did not ask you to.")]
    public async Task<IssueDismissal> DismissIssueAsync(
        [Description("The project's name or id.")] string project,
        [Description("The issue's id, as list_issues gives it.")] long id,
        [Description("FalsePositive or WontFix.")] DismissalReason reason,
        [Description("Why, for the people who read the issue later; at most 1000 characters.")] string? comment = null,
        CancellationToken ct = default)
    {
        var projectId = await ResolveAsync(project, ct);
        var (outcome, dismissal) = await dismissals.DismissAsync(id, projectId, reason, comment, IssueDismissals.Actor(User), ct);
        return outcome switch
        {
            DismissalOutcome.Done => dismissal!,
            DismissalOutcome.InvalidComment => throw new McpException($"The comment can be at most {Issue.MaxDismissalCommentLength} characters long."),
            _ => throw new McpException($"{project} has no issue {id}."),
        };
    }

    [McpServerTool(Name = "reopen_issue", Title = "Reopen an issue", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description(
        "Reopens a dismissed issue on every branch: it is open again where the branch's latest analysis still reports it, fixed elsewhere. "
        + "An issue that is not dismissed stays as it is.")]
    public async Task<string> ReopenIssueAsync(
        [Description("The project's name or id.")] string project,
        [Description("The issue's id, as list_issues or get_issue gives it.")] long id,
        CancellationToken ct = default)
    {
        var projectId = await ResolveAsync(project, ct);
        return await dismissals.ReopenAsync(id, projectId, ct) == DismissalOutcome.Done
            ? $"Issue {id} is no longer dismissed."
            : throw new McpException($"{project} has no issue {id}.");
    }

    private System.Security.Claims.ClaimsPrincipal User =>
        http.HttpContext?.User ?? throw new InvalidOperationException("MCP tools run inside an HTTP request.");

    private Uri DashboardUrl => AnalysisEndpoints.DashboardUrl(
        http.HttpContext?.Request ?? throw new InvalidOperationException("MCP tools run inside an HTTP request."), configuration);

    private async Task<Guid> ResolveAsync(string project, CancellationToken ct)
    {
        var text = project?.Trim() ?? "";
        if (Guid.TryParse(text, out var parsed) && await db.Projects.AnyAsync(p => p.Id == parsed, ct))
        {
            return parsed;
        }

        // Names are few and short: compare them here, exactly first, then ignoring case.
        var projects = await db.Projects.AsNoTracking().Select(p => new { p.Id, p.Name }).ToListAsync(ct);
        var match = projects.FirstOrDefault(p => string.Equals(p.Name, text, StringComparison.Ordinal))
            ?? projects.FirstOrDefault(p => string.Equals(p.Name, text, StringComparison.OrdinalIgnoreCase));
        return match?.Id ?? throw new McpException($"No project named '{text}'. list_projects lists them.");
    }
}
