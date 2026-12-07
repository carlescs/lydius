namespace Lydius.Worker;

public sealed class RetentionOptions
{
    public const string SectionName = "Retention";

    /// <summary>Time between successful retention cleanup runs.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromHours(24);

    /// <summary>Time before retrying after a failed cleanup run.</summary>
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromMinutes(15);
}
