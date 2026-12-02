using Lydius.Analyzers.Sca.Osv;
using Lydius.Core.Findings;
using Lydius.Testing;

namespace Lydius.Analyzers.Sca.Tests;

public sealed class AdvisorySeverityTests
{
    [Theory]
    [InlineData("GHSA-35jh-r3h4-6jhm", Severity.High)]
    [InlineData("GHSA-5crp-9r3c-p9vr", Severity.High)]
    [InlineData("GHSA-ghhp-997w-qr28", Severity.Critical)]
    [InlineData("GHSA-xvch-5gv4-984h", Severity.Critical)]
    [InlineData("MAL-2026-20765", Severity.Critical)]
    public void Fixture_advisories_get_expected_severity(string advisoryId, Severity expected)
    {
        var advisory = OsvJson.Deserialize(File.ReadAllText(TestPaths.Fixture("osv", advisoryId + ".json")));

        Assert.Equal(expected, AdvisorySeverity.FromOsv(advisory));
    }

    [Fact]
    public void Falls_back_to_cvss_then_to_unrated()
    {
        var withCvss = new OsvAdvisory
        {
            Id = "OSV-1",
            Severity = [new OsvSeverity("CVSS_V3", "CVSS:3.1/AV:N/AC:L/PR:L/UI:N/S:U/C:L/I:N/A:N")],
        };
        var unrated = new OsvAdvisory { Id = "OSV-2" };

        Assert.Equal(Severity.Medium, AdvisorySeverity.FromOsv(withCvss)); // 4.3
        Assert.Equal(AdvisorySeverity.Unrated, AdvisorySeverity.FromOsv(unrated));
    }

    [Theory]
    [InlineData("CVSS:3.1/AV:N/AC:L/PR:N/UI:N/S:U/C:H/I:H/A:H", 9.8)]
    [InlineData("CVSS:3.1/AV:N/AC:L/PR:N/UI:N/S:C/C:H/I:H/A:H", 10.0)]
    [InlineData("CVSS:3.1/AV:N/AC:L/PR:N/UI:R/S:C/C:L/I:L/A:N", 6.1)]
    [InlineData("CVSS:3.0/AV:L/AC:L/PR:L/UI:N/S:U/C:H/I:N/A:N", 5.5)]
    [InlineData("CVSS:3.1/AV:N/AC:L/PR:L/UI:N/S:U/C:L/I:N/A:N", 4.3)]
    [InlineData("CVSS:3.1/AV:N/AC:L/PR:N/UI:N/S:U/C:N/I:N/A:N", 0.0)]
    public void Computes_cvss3_base_scores(string vector, double expected)
    {
        Assert.True(Cvss3.TryGetBaseScore(vector, out var score));
        Assert.Equal(expected, score, precision: 1);
    }

    [Theory]
    [InlineData("CVSS:4.0/AV:N/AC:L/AT:N/PR:N/UI:N/VC:H/VI:H/VA:H/SC:N/SI:N/SA:N")]
    [InlineData("CVSS:3.1/AV:X/AC:L/PR:N/UI:N/S:U/C:H/I:H/A:H")]
    [InlineData("garbage")]
    public void Rejects_unsupported_vectors(string vector) =>
        Assert.False(Cvss3.TryGetBaseScore(vector, out _));
}
