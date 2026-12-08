using Lydius.Core.Contracts;
using Lydius.Data;
using Lydius.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Lydius.Api.Notifications;

/// <summary>
/// Decides who hears about what, and sends it to their devices (ADR 0028). Today one event: the quality gate failed,
/// on a project's main branch (on by default) or on a merge request (off by default). Other branches stay quiet: a
/// feature branch has no merge request yet, and its owner is watching CI anyway.
/// </summary>
internal sealed class PushNotifier(LydiusDbContext db, WebPushKeys keys, WebPushSender sender, IConfiguration configuration, TimeProvider time)
{
    private const int MaxBodyLength = 300;

    /// <summary>Notifies the users who asked for it about an analysis; does nothing unless its gate failed.</summary>
    public async Task NotifyAnalysisAsync(Guid analysisId, Uri? dashboardUrl, CancellationToken ct)
    {
        var analysis = await db.Analyses.AsNoTracking()
            .Where(a => a.Id == analysisId)
            .Select(a => new
            {
                a.Id,
                a.GateStatus,
                a.GateReason,
                a.CommitSha,
                a.MergeRequestId,
                a.TargetBranch,
                Branch = a.Branch!.Name,
                a.Branch.IsMain,
                ProjectId = a.Branch.ProjectId,
                Project = a.Branch.Project!.Name,
            })
            .SingleOrDefaultAsync(ct);
        if (analysis is null || analysis.GateStatus != GateStatus.Failed)
        {
            return;
        }

        var forMergeRequest = analysis.MergeRequestId is not null;
        if (!forMergeRequest && !analysis.IsMain)
        {
            return;
        }

        var users = forMergeRequest
            ? db.Users.Where(u => u.NotifyMergeRequestGateFailed)
            : db.Users.Where(u => u.NotifyMainGateFailed);
        var subscriptions = await db.PushSubscriptions.Where(s => users.Any(u => u.Id == s.UserId)).ToListAsync(ct);
        if (subscriptions.Count == 0)
        {
            return;
        }

        var where = forMergeRequest
            ? $"Merge request {analysis.MergeRequestId} ({analysis.Branch} → {analysis.TargetBranch})"
            : analysis.Branch;
        var commit = analysis.CommitSha.Length > 7 ? analysis.CommitSha[..7] : analysis.CommitSha;
        var message = new PushMessage(
            $"Quality gate failed · {analysis.Project}",
            Truncate($"{where} at {commit}: {analysis.GateReason}"),
            $"/analyses/{analysis.Id}",
            // A newer result for the same branch replaces the older one on the device.
            Tag: $"gate:{analysis.ProjectId}:{analysis.Branch}");
        await SendAsync(subscriptions, message, dashboardUrl, ct);
    }

    /// <summary>Sends a test notification to every device of a user; returns how many push services took it.</summary>
    public async Task<int> SendTestAsync(Guid userId, Uri? dashboardUrl, CancellationToken ct)
    {
        var subscriptions = await db.PushSubscriptions.Where(s => s.UserId == userId).ToListAsync(ct);
        var message = new PushMessage("Lydius notifications work", "You will be notified here when a quality gate fails.", "/account", Tag: "test");
        return await SendAsync(subscriptions, message, dashboardUrl, ct);
    }

    private async Task<int> SendAsync(List<PushSubscription> subscriptions, PushMessage message, Uri? dashboardUrl, CancellationToken ct)
    {
        if (subscriptions.Count == 0)
        {
            return 0;
        }

        var key = await keys.GetAsync(ct);
        var subject = Subject(dashboardUrl);
        var results = new PushResult[subscriptions.Count];
        await Parallel.ForEachAsync(
            Enumerable.Range(0, subscriptions.Count),
            new ParallelOptions { MaxDegreeOfParallelism = 8, CancellationToken = ct },
            async (i, token) => results[i] = await sender.SendAsync(subscriptions[i], message, key, subject, token));

        var now = time.GetUtcNow();
        for (var i = 0; i < subscriptions.Count; i++)
        {
            switch (results[i])
            {
                case PushResult.Delivered:
                    subscriptions[i].LastSentAt = now;
                    break;
                case PushResult.Gone:
                    db.PushSubscriptions.Remove(subscriptions[i]);
                    break;
            }
        }

        await db.SaveChangesAsync(ct);
        return results.Count(r => r == PushResult.Delivered);
    }

    /// <summary>
    /// The VAPID subject, how a push service contacts whoever runs the server: <c>Lydius:WebPush:Subject</c> (a
    /// <c>mailto:</c> or <c>https:</c> URL), else <c>Lydius:PublicUrl</c>, else the dashboard's URL.
    /// </summary>
    private string Subject(Uri? dashboardUrl)
    {
        if (configuration["Lydius:WebPush:Subject"] is { Length: > 0 } subject)
        {
            return subject.Trim();
        }

        return configuration["Lydius:PublicUrl"] is { Length: > 0 } publicUrl
            ? publicUrl.Trim()
            : dashboardUrl?.GetLeftPart(UriPartial.Authority) ?? "https://localhost";
    }

    private static string Truncate(string text) => text.Length <= MaxBodyLength ? text : text[..(MaxBodyLength - 1)] + "…";
}
