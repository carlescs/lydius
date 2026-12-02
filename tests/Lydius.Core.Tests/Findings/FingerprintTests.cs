using Lydius.Core.Findings;

namespace Lydius.Core.Tests.Findings;

public sealed class FingerprintTests
{
    [Fact]
    public void Same_inputs_give_same_fingerprint()
    {
        var a = Fingerprint.Compute("LY001", "src/App.cs", "App.Run()", "var x = 1;");
        var b = Fingerprint.Compute("LY001", "src/App.cs", "App.Run()", "var x = 1;");

        Assert.Equal(a, b);
        Assert.Equal(64, a.Value.Length);
    }

    [Theory]
    [InlineData(@"src\App.cs")]
    [InlineData("./src/App.cs")]
    [InlineData("/src/App.cs")]
    public void Path_separators_and_prefixes_are_normalized(string path)
    {
        var expected = Fingerprint.Compute("LY001", "src/App.cs", null, null);

        Assert.Equal(expected, Fingerprint.Compute("LY001", path, null, null));
    }

    [Fact]
    public void Whitespace_changes_in_snippet_do_not_change_fingerprint()
    {
        var a = Fingerprint.Compute("LY001", "a.cs", "M()", "var  x =\n\t1;");
        var b = Fingerprint.Compute("LY001", "a.cs", "M()", "var x = 1;");

        Assert.Equal(a, b);
    }

    [Theory]
    [InlineData("LY002", "a.cs", "M()", "x")]
    [InlineData("LY001", "b.cs", "M()", "x")]
    [InlineData("LY001", "a.cs", "N()", "x")]
    [InlineData("LY001", "a.cs", "M()", "y")]
    public void Any_identity_component_changes_fingerprint(string ruleId, string path, string symbol, string snippet)
    {
        var baseline = Fingerprint.Compute("LY001", "a.cs", "M()", "x");

        Assert.NotEqual(baseline, Fingerprint.Compute(ruleId, path, symbol, snippet));
    }

    [Fact]
    public void Parse_round_trips_value()
    {
        var original = Fingerprint.Compute("LY001", "a.cs", null, null);

        Assert.Equal(original, Fingerprint.Parse(original.Value.ToUpperInvariant()));
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("zz00000000000000000000000000000000000000000000000000000000000000")]
    public void Parse_rejects_invalid_values(string value) =>
        Assert.Throws<FormatException>(() => Fingerprint.Parse(value));
}
