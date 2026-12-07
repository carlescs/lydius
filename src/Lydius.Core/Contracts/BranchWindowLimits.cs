namespace Lydius.Core.Contracts;

/// <summary>
/// Valid bounds for how many days a branch or merge request stays in the active dashboard list
/// (<c>0</c> means show all regardless of age).
/// </summary>
public static class BranchWindowLimits
{
    public const int DefaultDays = 30;
    public const int MinimumDays = 0;
    public const int MaximumDays = 3650;

    public static bool IsValid(int days) => days is >= MinimumDays and <= MaximumDays;
}
