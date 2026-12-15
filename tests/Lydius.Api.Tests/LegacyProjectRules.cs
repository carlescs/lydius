using Lydius.Core.Rules;
using Lydius.Data;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Tests;

/// <summary>
/// Reads a project's rule columns in a database migrated to before ADR 0069, whose <c>DisabledRules</c> column the
/// current model no longer maps.
/// </summary>
internal static class LegacyProjectRules
{
    public sealed record Rules(string[] DisabledRules, RuleSettings RuleSettings);

    public static async Task<Rules> LegacyRulesAsync(this LydiusDbContext db, Guid projectId, CancellationToken ct)
    {
        var disabled = await db.Database
            .SqlQuery<string[]>($"""SELECT "DisabledRules" AS "Value" FROM projects WHERE "Id" = {projectId}""")
            .SingleAsync(ct);
        var settings = await db.Projects.Where(p => p.Id == projectId).Select(p => p.RuleSettings).SingleAsync(ct);
        return new Rules(disabled, settings);
    }
}
