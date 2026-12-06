namespace Lydius.Core.Rules;

/// <summary>The cyclomatic complexity a method may reach before <c>csharp/cyclomatic-complexity</c> reports it; each project sets its own maximum.</summary>
public static class ComplexityLimits
{
    /// <summary>The maximum of a project that never set one.</summary>
    public const int Default = 15;

    public const int Minimum = 1;

    public const int Maximum = 1000;

    public static bool IsValid(int value) => value is >= Minimum and <= Maximum;
}
