using Lydius.Analyzers.Sca.Matching;

namespace Lydius.Analyzers.Sca.Tests;

/// <summary>Maven's version order (Maven's own ComparableVersion tests, and versions seen in OSV's Maven ranges).</summary>
public sealed class MavenVersionTests
{
    [Theory]
    [InlineData("1", "2")]
    [InlineData("1.5", "2")]
    [InlineData("1", "2.5")]
    [InlineData("1.0", "1.1")]
    [InlineData("1.1", "1.2")]
    [InlineData("1.0.0", "1.1")]
    [InlineData("1.9", "1.10")]
    [InlineData("1.0-alpha-1", "1.0")]
    [InlineData("1.0-alpha-1", "1.0-alpha-2")]
    [InlineData("1.0-alpha-1", "1.0-beta-1")]
    [InlineData("1.0-beta-1", "1.0-SNAPSHOT")]
    [InlineData("1.0-SNAPSHOT", "1.0")]
    [InlineData("1.0-alpha-1-SNAPSHOT", "1.0-alpha-1")]
    [InlineData("1.0", "1.0-1")]
    [InlineData("1.0-1", "1.0-2")]
    [InlineData("1.0.0", "1.0-1")]
    [InlineData("2.0-1", "2.0.1")]
    [InlineData("2.0.1-klm", "2.0.1-lmn")]
    [InlineData("2.0.1", "2.0.1-xyz")]
    [InlineData("1.0-rc1", "1.0")]
    [InlineData("1.0-m1", "1.0-rc1")]
    [InlineData("1.0-cr1", "1.0")]
    [InlineData("1.0", "1.0-sp1")]
    [InlineData("1.0-sp1", "1.0-jre")]
    [InlineData("2.0-beta9", "2.0-rc1")]
    [InlineData("2.0-rc2", "2.0")]
    [InlineData("2.14.1", "2.15.0")]
    [InlineData("5.2.19.RELEASE", "5.2.20.RELEASE")]
    [InlineData("5.2.20.RELEASE", "5.3.0")]
    [InlineData("31.1-android", "31.1-jre")]
    [InlineData("4.1.107.Final", "4.1.108.Final")]
    [InlineData("1.0.0-M1", "1.0.0-RC1")]
    [InlineData("99999999999999999999", "100000000000000000000")]
    public void Orders_versions(string lower, string higher)
    {
        Assert.True(Compare(lower, higher) < 0, $"{lower} < {higher}");
        Assert.True(Compare(higher, lower) > 0, $"{higher} > {lower}");
    }

    [Theory]
    [InlineData("1", "1.0")]
    [InlineData("1", "1.0.0")]
    [InlineData("1.0", "1.0.0")]
    [InlineData("1-ga", "1")]
    [InlineData("1-final", "1")]
    [InlineData("1.0.RELEASE", "1.0")]
    [InlineData("1-cr1", "1-rc1")]
    [InlineData("1a1", "1-alpha-1")]
    [InlineData("1b2", "1-beta-2")]
    [InlineData("1m3", "1-milestone-3")]
    [InlineData("1X", "1x")]
    [InlineData("1.0.0.Final", "1")]
    public void Equal_versions(string x, string y)
    {
        Assert.Equal(0, Compare(x, y));
        Assert.True(VersionScheme.TryParse(Core.Dependencies.Ecosystem.Maven, x, out var a));
        Assert.True(VersionScheme.TryParse(Core.Dependencies.Ecosystem.Maven, y, out var b));
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Theory]
    [InlineData("")]
    [InlineData("[1.0,2.0)")]
    [InlineData("${spring.version}")]
    [InlineData("1.0 beta")]
    public void Ranges_properties_and_blanks_are_not_versions(string text) => Assert.False(MavenVersion.TryParse(text, out _));

    [Fact]
    public void A_version_keeps_its_text() => Assert.Equal("5.3.18.RELEASE", Parse("5.3.18.RELEASE").Text);

    private static int Compare(string x, string y) => Parse(x).CompareTo(Parse(y));

    private static MavenVersion Parse(string text)
    {
        Assert.True(MavenVersion.TryParse(text, out var version));
        return version;
    }
}
