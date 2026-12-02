namespace Lydius.Worker;

public sealed class AdvisorySyncOptions
{
    public const string SectionName = "AdvisorySync";

    public TimeSpan Interval { get; set; } = TimeSpan.FromHours(6);
}
