namespace Lydius.Core.Findings;

/// <summary>One construct that adds to a member's complexity.</summary>
/// <param name="Kind">Syntax construct that affects control flow, e.g. <c>if</c>, <c>case</c>, <c>&amp;&amp;</c>.</param>
/// <param name="Line">1-based line number in the file.</param>
/// <param name="Column">1-based start column in the line, if known.</param>
/// <param name="Weight">Complexity increment contributed by this point (1 for cyclomatic; 1 + nesting for nested cognitive constructs).</param>
public sealed record ComplexityPoint(string Kind, int Line, int? Column = null, int Weight = 1);

/// <summary>
/// How a member's complexity was calculated: <paramref name="Base"/> (1 for cyclomatic, 0 for cognitive) plus the
/// weights of <paramref name="Points"/>, compared against the project's <paramref name="Maximum"/>.
/// </summary>
public sealed record ComplexityBreakdown(
    int Complexity,
    int Maximum,
    IReadOnlyList<ComplexityPoint> Points,
    int Base = 1,
    string? Calculation = null)
{
    public const int MaxPoints = 2000;
    public const int MaxKindLength = 32;

    public bool Equals(ComplexityBreakdown? other) =>
        other is not null
        && Complexity == other.Complexity
        && Maximum == other.Maximum
        && Base == other.Base
        && string.Equals(Calculation, other.Calculation, StringComparison.Ordinal)
        && (Points is null ? other.Points is null : other.Points is not null && Points.SequenceEqual(other.Points));

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Complexity);
        hash.Add(Maximum);
        hash.Add(Base);
        hash.Add(Calculation, StringComparer.Ordinal);
        if (Points is not null)
        {
            foreach (var point in Points)
            {
                hash.Add(point);
            }
        }

        return hash.ToHashCode();
    }
}
