namespace Lydius.Core.Findings;

/// <summary>One decision point that adds 1 to a member's cyclomatic complexity.</summary>
/// <param name="Kind">Syntax construct that branches control flow, e.g. <c>if</c>, <c>case</c>, <c>&amp;&amp;</c>.</param>
/// <param name="Line">1-based line number in the file.</param>
/// <param name="Column">1-based start column in the line, if known.</param>
public sealed record ComplexityPoint(string Kind, int Line, int? Column = null);

/// <summary>
/// How a member's cyclomatic complexity was calculated: 1 for the base path plus one for each
/// decision point in <paramref name="Points"/>, compared against the project's <paramref name="Maximum"/>.
/// </summary>
public sealed record ComplexityBreakdown(int Complexity, int Maximum, IReadOnlyList<ComplexityPoint> Points)
{
    public const int MaxPoints = 2000;
    public const int MaxKindLength = 32;

    public bool Equals(ComplexityBreakdown? other) =>
        other is not null
        && Complexity == other.Complexity
        && Maximum == other.Maximum
        && (Points is null ? other.Points is null : other.Points is not null && Points.SequenceEqual(other.Points));

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Complexity);
        hash.Add(Maximum);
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
