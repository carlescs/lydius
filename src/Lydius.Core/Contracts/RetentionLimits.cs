namespace Lydius.Core.Contracts;

/// <summary>
/// Valid bounds for how many days historical analyses are kept before background cleanup removes them
/// (<c>0</c> means keep all analyses forever). The latest analysis of every branch is always kept.
/// </summary>
public static class RetentionLimits
{
    public const int DefaultDays = 90;
    public const int MinimumDays = 0;
    public const int MaximumDays = 3650;

    public static bool IsValid(int days) => days is >= MinimumDays and <= MaximumDays;
}
