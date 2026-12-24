using Lydius.Api.Issues;
using Lydius.Core.Findings;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Dashboard;

/// <summary>
/// The advisories open on the projects' main branches: the SCA findings of each project's latest main-branch analysis,
/// without the dismissed ones (ADR 0033, 0065, 0085).
/// </summary>
internal sealed class OpenAdvisories
{
    private readonly IQueryable<FindingRecord> _findings;
    private readonly IReadOnlyDictionary<Guid, (Guid Id, string Name)> _projectOfAnalysis;
    private readonly IReadOnlyDictionary<string, IReadOnlyList<string>> _ruleIdsOf;

    private OpenAdvisories(
        IQueryable<FindingRecord> findings,
        IReadOnlyDictionary<Guid, (Guid Id, string Name)> projectOfAnalysis,
        IReadOnlyDictionary<string, IReadOnlyList<string>> ruleIdsOf)
    {
        _findings = findings;
        _projectOfAnalysis = projectOfAnalysis;
        _ruleIdsOf = ruleIdsOf;
        AdvisoryIds = [.. ruleIdsOf.Keys];
    }

    /// <summary>Ids of the synced advisories that some project has open.</summary>
    public IReadOnlyList<string> AdvisoryIds { get; }

    public static async Task<OpenAdvisories> LoadAsync(LydiusDbContext db, CancellationToken ct)
    {
        var latestMain = await db.Projects
            .AsNoTracking()
            .Select(p => new
            {
                p.Id,
                p.Name,
                AnalysisId = db.Analyses
                    .Where(a => a.Branch!.ProjectId == p.Id && a.Branch.IsMain)
                    .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
                    .Select(a => (Guid?)a.Id)
                    .FirstOrDefault(),
            })
            .ToListAsync(ct);
        var projectOfAnalysis = latestMain
            .Where(p => p.AnalysisId is not null)
            .ToDictionary(p => p.AnalysisId!.Value, p => (p.Id, p.Name));
        var analysisIds = projectOfAnalysis.Keys.ToList();
        var findings = db.Findings
            .AsNoTracking()
            .Where(f => analysisIds.Contains(f.AnalysisId) && f.Kind == FindingKind.Sca)
            .NotDismissed(db);

        var ruleIds = await findings.Select(f => f.RuleId).Distinct().ToListAsync(ct);
        var synced = await db.Advisories.AsNoTracking().Where(a => ruleIds.Contains(a.Id)).Select(a => a.Id).ToListAsync(ct);
        var ruleIdsOf = new Dictionary<string, IReadOnlyList<string>>();
        foreach (var id in synced)
        {
            ruleIdsOf[id] = [id];
        }

        // Trivy reports a CVE, which OSV has as another name of its own advisory (ADR 0065).
        var others = ruleIds.Except(synced).ToList();
        if (others.Count > 0)
        {
            var byAlias = await db.Advisories
                .AsNoTracking()
                .Where(a => a.Aliases.Any(alias => others.Contains(alias)))
                .Select(a => new { a.Id, a.Aliases })
                .ToListAsync(ct);
            foreach (var advisory in byAlias)
            {
                ruleIdsOf[advisory.Id] = [.. ruleIdsOf.GetValueOrDefault(advisory.Id, []), .. advisory.Aliases.Intersect(others)];
            }
        }

        return new OpenAdvisories(findings, projectOfAnalysis, ruleIdsOf);
    }

    /// <summary>The projects that have each of the given advisories open, by name; advisories that affect none are left out.</summary>
    public async Task<ILookup<string, AffectedProject>> AffectedAsync(IReadOnlyCollection<string> advisoryIds, CancellationToken ct)
    {
        var rules = advisoryIds
            .SelectMany(id => _ruleIdsOf.GetValueOrDefault(id, []).Select(ruleId => (AdvisoryId: id, RuleId: ruleId)))
            .ToList();
        var ruleIds = rules.Select(r => r.RuleId).Distinct().ToList();
        if (ruleIds.Count == 0)
        {
            return Array.Empty<AffectedProject>().ToLookup(_ => "");
        }

        var findings = (await _findings
                .Where(f => ruleIds.Contains(f.RuleId))
                .OrderBy(f => f.Id)
                .Select(f => new { f.Id, f.AnalysisId, f.RuleId, f.FilePath, f.Message, f.IsNew })
                .ToListAsync(ct))
            .ToLookup(f => f.RuleId);

        return rules
            .SelectMany(r => findings[r.RuleId].Select(f => (r.AdvisoryId, Project: new AffectedProject(
                _projectOfAnalysis[f.AnalysisId].Id,
                _projectOfAnalysis[f.AnalysisId].Name,
                f.AnalysisId,
                f.Id,
                f.Message,
                f.IsNew,
                f.FilePath,
                ScaFindingMessage.AffectedPackages(f.Message)))))
            .OrderBy(a => a.Project.ProjectName, StringComparer.OrdinalIgnoreCase)
            .ToLookup(a => a.AdvisoryId, a => a.Project);
    }

    /// <summary>Reads a <c>scope</c> query parameter: <c>all</c> (also when missing) or <c>projects</c>; null for anything else.</summary>
    public static FeedScope? ParseScope(string? scope) => scope switch
    {
        null => FeedScope.All,
        _ when string.Equals(scope, "all", StringComparison.OrdinalIgnoreCase) => FeedScope.All,
        _ when string.Equals(scope, "projects", StringComparison.OrdinalIgnoreCase) => FeedScope.Projects,
        _ => null,
    };
}
