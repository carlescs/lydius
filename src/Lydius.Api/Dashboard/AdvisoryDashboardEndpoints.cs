using System.Text.Json;
using Lydius.Api.Auth;
using Lydius.Api.Issues;
using Lydius.Analyzers.Sca.Osv;
using Lydius.Core.Dependencies;
using Lydius.Core.Findings;
using Lydius.Data;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Dashboard;

/// <summary>Read-only advisory (CVE) endpoints for the dashboard, for signed-in users or the admin key (ADR 0015).</summary>
internal static class AdvisoryDashboardEndpoints
{
    public static IEndpointRouteBuilder MapAdvisoryDashboardEndpoints(this IEndpointRouteBuilder routes)
    {
        var api = routes.MapGroup("").RequireAuthorization(LydiusAuthentication.ReaderPolicy);

        api.MapGet("/advisories", ListAdvisoriesAsync);
        api.MapGet("/advisories/{id}", GetAdvisoryAsync);

        return routes;
    }

    private static async Task<IResult> ListAdvisoriesAsync(
        [AsParameters] AdvisoryListFilter filter,
        LydiusDbContext db,
        CancellationToken ct)
    {
        var scope = OpenAdvisories.ParseScope(filter.Scope);
        if (scope is null)
        {
            return Results.BadRequest($"Unknown scope '{filter.Scope}'. Expected all or projects.");
        }

        var open = await OpenAdvisories.LoadAsync(db, ct);

        // Withdrawn advisories never match anything (ADR 0057); they stay out of the list.
        var query = db.Advisories.AsNoTracking().Where(a => a.Withdrawn == null);

        if (scope == FeedScope.Projects)
        {
            var openIds = open.AdvisoryIds;
            query = query.Where(a => openIds.Contains(a.Id));
        }

        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var pattern = $"%{filter.Q.Trim()}%";
            query = query.Where(a =>
                EF.Functions.ILike(a.Id, pattern)
                || (a.Summary != null && EF.Functions.ILike(a.Summary, pattern))
                || a.Aliases.Any(alias => EF.Functions.ILike(alias, pattern)));
        }

        if (filter.Severity is { Length: > 0 } severities)
        {
            query = query.Where(a => severities.Contains(a.Severity));
        }

        if (!string.IsNullOrWhiteSpace(filter.Ecosystem))
        {
            if (!TryParseEcosystem(filter.Ecosystem, out var ecosystem))
            {
                return Results.BadRequest($"Unknown ecosystem '{filter.Ecosystem}'. Expected npm, NuGet or Maven.");
            }

            query = query.Where(a => a.Packages.Any(p => p.Ecosystem == ecosystem));
        }

        var asc = string.Equals(filter.Dir, "asc", StringComparison.OrdinalIgnoreCase)
            || (!string.Equals(filter.Dir, "desc", StringComparison.OrdinalIgnoreCase) && filter.Sort == "id");

        query = (filter.Sort, asc) switch
        {
            ("id", true) => query.OrderBy(a => a.Id),
            ("id", false) => query.OrderByDescending(a => a.Id),
            ("published", true) => query.OrderByDescending(a => a.Published != null).ThenBy(a => a.Published).ThenBy(a => a.Id),
            ("published", false) => query.OrderByDescending(a => a.Published != null).ThenByDescending(a => a.Published).ThenBy(a => a.Id),
            ("modified", true) => query.OrderBy(a => a.Modified).ThenBy(a => a.Id),
            ("modified", false) => query.OrderByDescending(a => a.Modified).ThenBy(a => a.Id),
            (_, true) => query.OrderBy(a => a.Severity).ThenBy(a => a.Id),
            (_, false) => query.OrderByDescending(a => a.Severity).ThenBy(a => a.Id),
        };

        var (pageNumber, size) = FindingQueries.Paging(filter.Page, filter.PageSize, DashboardEndpoints.DefaultPageSize, DashboardEndpoints.MaxPageSize);
        var total = await query.CountAsync(ct);
        var rows = await query
            .Skip((pageNumber - 1) * size).Take(size)
            .Select(a => new
            {
                a.Id, a.Summary, a.Severity, a.Aliases, a.Published, a.Modified, a.Withdrawn,
                Packages = a.Packages.OrderBy(p => p.Ecosystem).ThenBy(p => p.Name)
                    .Select(p => new AdvisoryPackageRef(p.Ecosystem, p.Name)).ToList(),
            })
            .ToListAsync(ct);
        var affected = await open.AffectedAsync([.. rows.Select(r => r.Id)], ct);
        var items = rows.Select(r => new AdvisoryListItem(
            r.Id, r.Summary, r.Severity, r.Aliases, r.Published, r.Modified, r.Withdrawn, r.Packages, [.. affected[r.Id]])).ToList();

        return Results.Ok(new PagedResult<AdvisoryListItem>(items, total, pageNumber, size));
    }

    /// <summary>Parses an ecosystem filter value case-insensitively, in the OSV wire names.</summary>
    private static bool TryParseEcosystem(string? value, out Ecosystem ecosystem)
    {
        if (EcosystemExtensions.TryParseOsvName(value, out ecosystem))
        {
            return true;
        }

        foreach (var name in new[] { "NuGet", "npm", "Maven" })
        {
            if (string.Equals(name, value, StringComparison.OrdinalIgnoreCase))
            {
                return EcosystemExtensions.TryParseOsvName(name, out ecosystem);
            }
        }

        ecosystem = default;
        return false;
    }

    private static async Task<IResult> GetAdvisoryAsync(string id, LydiusDbContext db, CancellationToken ct)
    {
        var advisory = await db.Advisories
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new
            {
                a.Id, a.Summary, a.Severity, a.Aliases, a.Published, a.Modified, a.Withdrawn,
                Packages = a.Packages
                    .OrderBy(p => p.Ecosystem).ThenBy(p => p.Name)
                    .Select(p => new { p.Ecosystem, p.Name, p.AffectedJson })
                    .ToList(),
            })
            .SingleOrDefaultAsync(ct);

        if (advisory is null)
        {
            return Results.NotFound();
        }

        var packages = advisory.Packages.Select(p =>
        {
            var affected = JsonSerializer.Deserialize<OsvAffected>(p.AffectedJson, OsvJson.Options)!;
            return new AdvisoryPackageDetail(
                p.Ecosystem,
                p.Name,
                [.. affected.Ranges
                    .Where(r => r.Type is "SEMVER" or "ECOSYSTEM")
                    .Select(r => new AdvisoryRange(r.Type,
                        [.. r.Events.Select(e => new AdvisoryRangeEvent(e.Introduced, e.Fixed, e.LastAffected, e.Limit))]))],
                affected.Versions);
        }).ToList();

        var open = await OpenAdvisories.LoadAsync(db, ct);
        var affected = await open.AffectedAsync([advisory.Id], ct);

        return Results.Ok(new AdvisoryDetail(
            advisory.Id, advisory.Summary, advisory.Severity, advisory.Aliases,
            advisory.Published, advisory.Modified, advisory.Withdrawn, packages, [.. affected[advisory.Id]]));
    }
}

/// <summary>Query string of <c>GET /api/advisories</c>: <c>?q=lodash&amp;severity=High&amp;ecosystem=npm&amp;sort=published&amp;page=2</c>.</summary>
/// <param name="Q">Free-text search over the id, summary and aliases.</param>
/// <param name="Severity">Only advisories of these severities.</param>
/// <param name="Ecosystem">Only advisories affecting packages of this ecosystem: npm, NuGet or Maven (any casing).</param>
/// <param name="Sort">One of <c>severity</c> (default), <c>id</c>, <c>published</c>, <c>modified</c>.</param>
/// <param name="Scope"><c>projects</c> for only the advisories open on a project's main branch; <c>all</c> (default) for every one.</param>
/// <param name="Dir">Sort direction: <c>asc</c> or <c>desc</c>.</param>
internal sealed record AdvisoryListFilter(
    string? Q,
    Severity[]? Severity,
    string? Ecosystem,
    string? Sort,
    string? Dir,
    int? Page,
    int? PageSize,
    string? Scope);
