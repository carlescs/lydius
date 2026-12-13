using System.Text.Json.Serialization;

namespace Lydius.Data.Entities;

/// <summary>Whether a scheduled task is running now or waiting for its next run.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ScheduledTaskStatus>))]
public enum ScheduledTaskStatus
{
    Idle = 0,
    Running = 1,
}

/// <summary>How a task's latest finished run ended.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ScheduledTaskOutcome>))]
public enum ScheduledTaskOutcome
{
    Succeeded = 0,
    Failed = 1,
}

/// <summary>
/// The state of one task the worker runs on a schedule (ADR 0066). The worker writes it, the API reads it for the
/// dashboard's tasks page; there is one row per task, holding its latest run.
/// </summary>
public sealed class ScheduledTask
{
    public const int MaxNameLength = 100;
    public const int MaxTitleLength = 200;
    public const int MaxDescriptionLength = 500;
    public const int MaxSummaryLength = 500;
    public const int MaxErrorLength = 2000;

    /// <summary>Stable identifier, such as <c>advisory-sync</c>.</summary>
    public string Name { get; set; } = "";

    public string Title { get; set; } = "";

    public string Description { get; set; } = "";

    public ScheduledTaskStatus Status { get; set; }

    /// <summary>Time between runs after a success, in seconds.</summary>
    public int IntervalSeconds { get; set; }

    public DateTimeOffset? LastStartedAt { get; set; }

    public DateTimeOffset? LastFinishedAt { get; set; }

    /// <summary>Null until the task finished a run.</summary>
    public ScheduledTaskOutcome? LastOutcome { get; set; }

    /// <summary>What the latest successful or failed run did, in a sentence.</summary>
    public string? LastSummary { get; set; }

    public string? LastError { get; set; }

    /// <summary>When the worker plans to run the task next; null while it runs.</summary>
    public DateTimeOffset? NextRunAt { get; set; }

    /// <summary>When an admin asked to run this task right away; cleared when the run starts.</summary>
    public DateTimeOffset? RunRequestedAt { get; set; }

    /// <summary>The last time the worker touched the row: tells whether the worker is alive.</summary>
    public DateTimeOffset UpdatedAt { get; set; }
}
