using Lydius.Core.Findings;

namespace Lydius.Core.Tests.Findings;

public sealed class ComplexityBreakdownTests
{
    [Fact]
    public void Equal_when_values_and_points_match_across_list_implementations()
    {
        ComplexityBreakdown fromArray = new(3, 1, [new("if", 11, 5), new("?:", 12, 9)]);
        ComplexityBreakdown fromList = new(3, 1, new List<ComplexityPoint> { new("if", 11, 5), new("?:", 12, 9) });

        Assert.Equal(fromArray, fromList);
        Assert.True(fromArray == fromList);
        Assert.Equal(fromArray.GetHashCode(), fromList.GetHashCode());
    }

    [Fact]
    public void Not_equal_when_values_or_points_differ()
    {
        ComplexityBreakdown baseline = new(3, 1, [new("if", 11, 5), new("?:", 12, 9)]);

        Assert.NotEqual(baseline, baseline with { Complexity = 4 });
        Assert.NotEqual(baseline, baseline with { Maximum = 2 });
        Assert.NotEqual(baseline, baseline with { Base = 0 });
        Assert.NotEqual(baseline, baseline with { Calculation = "Cognitive" });
        Assert.NotEqual(baseline, baseline with { Points = [new("if", 11, 5, 2), new("?:", 12, 9)] });
        Assert.NotEqual(baseline, baseline with { Points = [new("if", 11, 5), new("&&", 12, 9)] });
        Assert.NotEqual(baseline, baseline with { Points = [new("if", 11, 5)] });
    }
}
