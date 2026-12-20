using System.Collections.Concurrent;
using Lydius.Api.Live;
using Lydius.Api.Notifications;
using Lydius.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Lydius.Api.Advisories;

/// <summary>
/// Listens on <see cref="AdvisoryAnalysisNotifications.Channel"/> for new analysis snapshots created by the worker
/// when newly synced advisories affect a project's main branch, publishing a SignalR live update and queuing Web Push
/// notifications when new advisories are introduced.
/// </summary>
internal sealed partial class AdvisoryAnalysisListener(
    IServiceScopeFactory scopes,
    LiveUpdates live,
    PushNotificationQueue notifications,
    IConfiguration configuration,
    ILogger<AdvisoryAnalysisListener> logger) : BackgroundService
{
    internal static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ListenAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LogListenFailed(logger, ex, RetryDelay);
            }

            try
            {
                await Task.Delay(RetryDelay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task ListenAsync(CancellationToken ct)
    {
        await using var connection = await OpenAsync(ct);
        var pending = new ConcurrentQueue<Guid>();
        connection.Notification += (_, e) =>
        {
            if (e.Channel == AdvisoryAnalysisNotifications.Channel && Guid.TryParse(e.Payload, out var analysisId))
            {
                pending.Enqueue(analysisId);
            }
        };

        await using (var listen = new NpgsqlCommand($"LISTEN {AdvisoryAnalysisNotifications.Channel}", connection))
        {
            await listen.ExecuteNonQueryAsync(ct);
        }

        while (!ct.IsCancellationRequested)
        {
            await connection.WaitAsync(ct);
            while (pending.TryDequeue(out var analysisId))
            {
                await HandleAnalysisAsync(analysisId, ct);
            }
        }
    }

    private async Task HandleAnalysisAsync(Guid analysisId, CancellationToken ct)
    {
        Guid projectId;
        int advisoryNewIssues;
        await using (var scope = scopes.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LydiusDbContext>();
            var info = await db.Analyses
                .AsNoTracking()
                .Where(a => a.Id == analysisId)
                .Select(a => new { a.Branch!.ProjectId, a.AdvisoryNewIssues })
                .SingleOrDefaultAsync(ct);
            if (info is null)
            {
                return;
            }

            projectId = info.ProjectId;
            advisoryNewIssues = info.AdvisoryNewIssues;
        }

        await live.PublishAsync(LiveUpdates.AnalysisKind, projectId);
        if (advisoryNewIssues > 0)
        {
            var dashboardUrl = Uri.TryCreate(configuration["Lydius:PublicUrl"], UriKind.Absolute, out var uri) ? uri : null;
            notifications.Enqueue(new AnalysisNotification(analysisId, dashboardUrl, IsAdvisorySync: true));
        }
    }

    private async Task<NpgsqlConnection> OpenAsync(CancellationToken ct)
    {
        string? connectionString;
        await using (var scope = scopes.CreateAsyncScope())
        {
            connectionString = scope.ServiceProvider.GetRequiredService<LydiusDbContext>().Database.GetConnectionString();
        }

        var builder = new NpgsqlConnectionStringBuilder(connectionString)
        {
            KeepAlive = 30,
            Pooling = false,
        };
        var connection = new NpgsqlConnection(builder.ConnectionString);
        try
        {
            await connection.OpenAsync(ct);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Listening for advisory analysis notifications failed; retrying in {Delay}")]
    private static partial void LogListenFailed(ILogger logger, Exception exception, TimeSpan delay);
}
