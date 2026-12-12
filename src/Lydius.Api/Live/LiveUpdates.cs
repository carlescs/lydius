using Microsoft.AspNetCore.SignalR;

namespace Lydius.Api.Live;

/// <summary>What changed. Carries no data, only where to look: the dashboard fetches the new state through the API.</summary>
/// <param name="Kind">One of <see cref="LiveUpdates"/>'s kinds.</param>
/// <param name="ProjectId">The project it concerns, or null when it concerns every project or is not known.</param>
public sealed record LiveChange(string Kind, Guid? ProjectId);

/// <summary>Tells connected dashboards that data changed, so their pages refresh (ADR 0056).</summary>
internal sealed partial class LiveUpdates(IHubContext<LiveHub> hub, ILogger<LiveUpdates> logger)
{
    public const string ChangedMethod = "changed";

    /// <summary>An analysis was uploaded: the project's analyses, issues, trends and overview changed.</summary>
    public const string AnalysisKind = "analysis";

    /// <summary>Issues were dismissed or reopened.</summary>
    public const string IssuesKind = "issues";

    /// <summary>A project was created, changed (settings, quality gate) or deleted.</summary>
    public const string ProjectKind = "project";

    /// <summary>Server-wide settings that affect results, such as the default quality gate.</summary>
    public const string SettingsKind = "settings";

    /// <summary>The worker started, finished or failed a scheduled task (ADR 0066).</summary>
    public const string TasksKind = "tasks";

    /// <summary>Sends the change to every connected dashboard. Never throws: a missed update must not fail the request that caused it.</summary>
    public async Task PublishAsync(string kind, Guid? projectId = null)
    {
        try
        {
            await hub.Clients.All.SendAsync(ChangedMethod, new LiveChange(kind, projectId));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogPublishFailed(ex, kind);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not send the live update '{Kind}'.")]
    private partial void LogPublishFailed(Exception exception, string kind);
}
