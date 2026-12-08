using Lydius.Core.Contracts;
using Lydius.Core.Findings;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Analyses;

/// <summary>
/// Stores the code that fixed the baseline's findings, as the CLI found it after the upload (ADR 0040). Only findings
/// of the analysis's baseline that the analysis no longer reports, and whose code the baseline has, take a fix;
/// secrets never do.
/// Uploading a finding's fix again replaces it.
/// </summary>
internal sealed class FixSnippetService(LydiusDbContext db)
{
    /// <returns>Null when the analysis is not one of the project's; otherwise errors by field, or how many fixes were stored.</returns>
    public async Task<FixesResult?> StoreAsync(Guid projectId, Guid analysisId, FixesUploadRequest request, CancellationToken ct)
    {
        var analysis = await db.Analyses
            .AsNoTracking()
            .Where(a => a.Id == analysisId && a.Branch!.ProjectId == projectId)
            .Select(a => new { a.BaselineAnalysisId })
            .SingleOrDefaultAsync(ct);
        if (analysis is null)
        {
            return null;
        }

        var errors = Validate(request);
        if (errors.Count > 0)
        {
            return new FixesResult(errors, 0);
        }

        var ids = request.Fixes.Select(f => f.FindingId).ToArray();
        var fixable = analysis.BaselineAnalysisId is not { } baselineId
            ? []
            : (await db.Findings
                    .Where(f => f.AnalysisId == baselineId && ids.Contains(f.Id) && f.SnippetHash != null && f.Kind != FindingKind.Secret
                        && !db.Findings.Any(c => c.AnalysisId == analysisId && c.Fingerprint == f.Fingerprint))
                    .Select(f => f.Id)
                    .ToListAsync(ct))
                .ToHashSet();
        for (var i = 0; i < request.Fixes.Count; i++)
        {
            if (!fixable.Contains(request.Fixes[i].FindingId))
            {
                Add(errors, $"fixes[{i}].findingId", "Not a finding with code that this analysis fixed.");
            }
        }

        if (errors.Count > 0)
        {
            return new FixesResult(errors, 0);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var blobs = new Dictionary<string, string>(StringComparer.Ordinal);
        var records = request.Fixes.Select(f =>
        {
            string? hash = null;
            if (f.Snippet is { } snippet)
            {
                hash = DependencySnapshotJson.Sha256Hex(snippet.Text);
                blobs.TryAdd(hash, snippet.Text);
            }

            return new FixSnippet
            {
                AnalysisId = analysisId,
                FindingId = f.FindingId,
                SnippetStartLine = f.Snippet?.StartLine,
                SnippetHash = hash,
                FileRemoved = f.FileRemoved,
            };
        }).ToList();

        await ContentBlobs.EnsureAsync(db, blobs, ct);
        await db.FixSnippets.Where(x => x.AnalysisId == analysisId && ids.Contains(x.FindingId)).ExecuteDeleteAsync(ct);
        db.FixSnippets.AddRange(records);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new FixesResult([], records.Count);
    }

    internal static Dictionary<string, string[]> Validate(FixesUploadRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.Fixes is null || request.Fixes.Count == 0 || request.Fixes.Count > FixedFindingCode.MaxFixes)
        {
            Add(errors, "fixes", $"1 to {FixedFindingCode.MaxFixes} fixes.");
            return errors;
        }

        var seen = new HashSet<long>();
        for (var i = 0; i < request.Fixes.Count && errors.Count < 20; i++)
        {
            var fix = request.Fixes[i];
            if (fix is null)
            {
                Add(errors, $"fixes[{i}]", "A fix is required.");
                continue;
            }

            if (!seen.Add(fix.FindingId))
            {
                Add(errors, $"fixes[{i}].findingId", "Each finding at most once.");
            }

            if (fix.FileRemoved == (fix.Snippet is not null))
            {
                Add(errors, $"fixes[{i}]", "Either a snippet, or fileRemoved without one.");
            }
            else if (fix.Snippet is { } snippet && (snippet.StartLine < 1 || snippet.Text is null || snippet.Text.Length > CodeSnippet.MaxLength))
            {
                Add(errors, $"fixes[{i}].snippet", $"A 1-based start line and at most {CodeSnippet.MaxLength} characters of text.");
            }
        }

        return errors;
    }

    private static void Add(Dictionary<string, string[]> errors, string field, string message) =>
        errors[field] = errors.TryGetValue(field, out var list) ? [.. list, message] : [message];
}

/// <param name="Errors">Errors by field; empty when the fixes were stored.</param>
internal sealed record FixesResult(Dictionary<string, string[]> Errors, int Stored);
