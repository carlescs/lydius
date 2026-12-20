using System.Threading.Channels;

namespace Lydius.Api.Notifications;

/// <summary>An analysis to tell users about, with the dashboard URL its upload came in on.</summary>
internal sealed record AnalysisNotification(Guid AnalysisId, Uri? DashboardUrl, bool IsAdvisorySync = false);

/// <summary>
/// Hands analyses from the upload endpoint to <see cref="PushNotificationWorker"/>, so the CLI never waits for push
/// services. In memory: a notification still queued when the API stops is lost, which is acceptable for an alert.
/// </summary>
internal sealed class PushNotificationQueue
{
    private readonly Channel<AnalysisNotification> channel = Channel.CreateBounded<AnalysisNotification>(
        new BoundedChannelOptions(1000) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true });

    public void Enqueue(AnalysisNotification notification) => channel.Writer.TryWrite(notification);

    public IAsyncEnumerable<AnalysisNotification> ReadAllAsync(CancellationToken ct) => channel.Reader.ReadAllAsync(ct);
}

/// <summary>Sends the queued notifications, one analysis at a time.</summary>
internal sealed partial class PushNotificationWorker(PushNotificationQueue queue, IServiceScopeFactory scopes, ILogger<PushNotificationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var notification in queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var notifier = scope.ServiceProvider.GetRequiredService<PushNotifier>();
                if (notification.IsAdvisorySync)
                {
                    await notifier.NotifyAdvisoryMatchAsync(notification.AnalysisId, notification.DashboardUrl, stoppingToken);
                }
                else
                {
                    await notifier.NotifyAnalysisAsync(notification.AnalysisId, notification.DashboardUrl, stoppingToken);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                LogFailed(logger, ex, notification.AnalysisId);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Could not send the notifications for analysis {AnalysisId}.")]
    private static partial void LogFailed(ILogger logger, Exception exception, Guid analysisId);
}
