namespace Lydius.Worker.Tasks;

/// <summary>A task the worker runs on a schedule, as the tasks page shows it.</summary>
/// <param name="Name">Stable identifier, also the row key in the database.</param>
/// <param name="Title">Short name for people.</param>
/// <param name="Description">What the task does.</param>
/// <param name="Interval">Time between runs after a success.</param>
internal sealed record ScheduledTaskDefinition(string Name, string Title, string Description, TimeSpan Interval)
{
    public const string AdvisorySyncName = "advisory-sync";
    public const string RetentionName = "retention-cleanup";

    public static ScheduledTaskDefinition AdvisorySync(TimeSpan interval) => new(
        AdvisorySyncName,
        "Advisory sync",
        "Downloads new and changed vulnerability advisories from OSV for the NuGet, npm and Maven ecosystems.",
        interval);

    public static ScheduledTaskDefinition Retention(TimeSpan interval) => new(
        RetentionName,
        "Retention cleanup",
        "Removes expired branches and analyses, and the snapshots and content nobody uses any more.",
        interval);
}
