using Lydius.Analyzers.Sca.Matching;
using Lydius.Analyzers.Sca.Osv;
using Lydius.Core.Dependencies;
using Lydius.Testing;

namespace Lydius.Analyzers.Sca.Tests;

/// <summary>Version matching against real OSV advisories for well-known vulnerable packages.</summary>
public sealed class AffectedVersionMatcherTests
{
    [Theory]
    // GHSA-35jh-r3h4-6jhm: lodash < 4.17.21 (introduced 0, fixed 4.17.21)
    [InlineData("GHSA-35jh-r3h4-6jhm", "npm", "lodash", "4.17.20", true, "4.17.21")]
    [InlineData("GHSA-35jh-r3h4-6jhm", "npm", "lodash", "1.0.0", true, "4.17.21")]
    [InlineData("GHSA-35jh-r3h4-6jhm", "npm", "lodash", "4.17.21", false, "")]
    [InlineData("GHSA-35jh-r3h4-6jhm", "npm", "lodash", "4.17.21-beta.1", true, "4.17.21")]
    // ... lodash.template: last_affected 4.5.0, no fix
    [InlineData("GHSA-35jh-r3h4-6jhm", "npm", "lodash.template", "4.5.0", true, "")]
    [InlineData("GHSA-35jh-r3h4-6jhm", "npm", "lodash.template", "4.5.1", false, "")]
    // GHSA-xvch-5gv4-984h: minimist < 0.2.4, and >= 1.0.0 < 1.2.6
    [InlineData("GHSA-xvch-5gv4-984h", "npm", "minimist", "0.0.8", true, "0.2.4")]
    [InlineData("GHSA-xvch-5gv4-984h", "npm", "minimist", "0.2.4", false, "")]
    [InlineData("GHSA-xvch-5gv4-984h", "npm", "minimist", "0.3.0", false, "")]
    [InlineData("GHSA-xvch-5gv4-984h", "npm", "minimist", "1.0.0", true, "1.2.6")]
    [InlineData("GHSA-xvch-5gv4-984h", "npm", "minimist", "1.2.5", true, "1.2.6")]
    [InlineData("GHSA-xvch-5gv4-984h", "npm", "minimist", "1.2.6", false, "")]
    // GHSA-5crp-9r3c-p9vr: Newtonsoft.Json < 13.0.1
    [InlineData("GHSA-5crp-9r3c-p9vr", "NuGet", "Newtonsoft.Json", "12.0.3", true, "13.0.1")]
    [InlineData("GHSA-5crp-9r3c-p9vr", "NuGet", "Newtonsoft.Json", "13.0.1", false, "")]
    [InlineData("GHSA-5crp-9r3c-p9vr", "NuGet", "Newtonsoft.Json", "13.0.1.0", false, "")]
    [InlineData("GHSA-5crp-9r3c-p9vr", "NuGet", "Newtonsoft.Json", "13.0.3", false, "")]
    [InlineData("GHSA-5crp-9r3c-p9vr", "NuGet", "Newtonsoft.Json", "13.0.1-BETA1", true, "13.0.1")]
    // GHSA-ghhp-997w-qr28: System.Text.Encodings.Web [4.0.0, 4.5.1), [4.6.0, 4.7.2), [5.0.0, 5.0.1)
    [InlineData("GHSA-ghhp-997w-qr28", "NuGet", "System.Text.Encodings.Web", "4.5.0", true, "4.5.1")]
    [InlineData("GHSA-ghhp-997w-qr28", "NuGet", "System.Text.Encodings.Web", "4.5.1", false, "")]
    [InlineData("GHSA-ghhp-997w-qr28", "NuGet", "System.Text.Encodings.Web", "4.7.1", true, "4.7.2")]
    [InlineData("GHSA-ghhp-997w-qr28", "NuGet", "System.Text.Encodings.Web", "5.0.0", true, "5.0.1")]
    [InlineData("GHSA-ghhp-997w-qr28", "NuGet", "System.Text.Encodings.Web", "6.0.0", false, "")]
    [InlineData("GHSA-ghhp-997w-qr28", "NuGet", "System.Text.Encodings.Web", "3.9.0", false, "")]
    // GHSA-jfh8-c2jp-5v3q (Log4Shell): log4j-core [2.13.0, 2.15.0), [2.0-beta9, 2.3.1), [2.4, 2.12.2)
    [InlineData("GHSA-jfh8-c2jp-5v3q", "Maven", "org.apache.logging.log4j:log4j-core", "2.14.1", true, "2.15.0")]
    [InlineData("GHSA-jfh8-c2jp-5v3q", "Maven", "org.apache.logging.log4j:log4j-core", "2.15.0", false, "")]
    [InlineData("GHSA-jfh8-c2jp-5v3q", "Maven", "org.apache.logging.log4j:log4j-core", "2.0-rc1", true, "2.3.1")]
    [InlineData("GHSA-jfh8-c2jp-5v3q", "Maven", "org.apache.logging.log4j:log4j-core", "2.0-beta8", false, "")]
    [InlineData("GHSA-jfh8-c2jp-5v3q", "Maven", "org.apache.logging.log4j:log4j-core", "2.3.1", false, "")]
    [InlineData("GHSA-jfh8-c2jp-5v3q", "Maven", "org.apache.logging.log4j:log4j-core", "2.12.1", true, "2.12.2")]
    [InlineData("GHSA-jfh8-c2jp-5v3q", "Maven", "org.apache.logging.log4j:log4j-core", "2.12.2", false, "")]
    // GHSA-36p3-wjmg-h94x (Spring4Shell): spring-beans < 5.2.20.RELEASE, [5.3.0, 5.3.18)
    [InlineData("GHSA-36p3-wjmg-h94x", "Maven", "org.springframework:spring-beans", "5.2.19.RELEASE", true, "5.2.20.RELEASE")]
    [InlineData("GHSA-36p3-wjmg-h94x", "Maven", "org.springframework:spring-beans", "5.2.20.RELEASE", false, "")]
    [InlineData("GHSA-36p3-wjmg-h94x", "Maven", "org.springframework:spring-beans", "5.3.17", true, "5.3.18")]
    [InlineData("GHSA-36p3-wjmg-h94x", "Maven", "org.springframework:spring-beans", "5.3.18", false, "")]
    [InlineData("GHSA-36p3-wjmg-h94x", "Maven", "org.springframework:spring-beans", "6.0.0", false, "")]
    // MAL-2026-20765: explicit versions list only
    [InlineData("MAL-2026-20765", "NuGet", "InitializeCustomButton", "1.0.0", true, "")]
    [InlineData("MAL-2026-20765", "NuGet", "InitializeCustomButton", "1.0.1", false, "")]
    public void Matches_known_vulnerable_versions(
        string advisoryId, string ecosystemName, string package, string version, bool expectedAffected, string expectedFix)
    {
        Assert.True(EcosystemExtensions.TryParseOsvName(ecosystemName, out var ecosystem));
        var advisory = OsvJson.Deserialize(File.ReadAllText(TestPaths.Fixture("osv", advisoryId + ".json")));

        var results = advisory.Affected
            .Where(a => a.Package?.Ecosystem == ecosystemName && a.Package.Name == package)
            .Select(a => AffectedVersionMatcher.Evaluate(ecosystem, a, version))
            .ToList();

        Assert.NotEmpty(results);
        Assert.Equal(expectedAffected, results.Any(r => r.IsAffected));
        Assert.Equal(expectedFix, string.Join(",", results.SelectMany(r => r.FixedVersions)));
    }

    [Fact]
    public void Events_are_sorted_before_evaluation()
    {
        var affected = Affected("SEMVER", new OsvEvent { Fixed = "2.0.0" }, new OsvEvent { Introduced = "1.0.0" });

        Assert.True(AffectedVersionMatcher.Evaluate(Ecosystem.Npm, affected, "1.5.0").IsAffected);
        Assert.False(AffectedVersionMatcher.Evaluate(Ecosystem.Npm, affected, "0.9.0").IsAffected);
    }

    [Theory]
    [InlineData("1.0.0-alpha.2", true)]
    [InlineData("1.0.0-alpha.10", false)]
    [InlineData("1.0.0-beta", false)]
    public void SemVer_prerelease_identifiers_compare_numerically(string version, bool expected)
    {
        var affected = Affected("SEMVER", new OsvEvent { Introduced = "0" }, new OsvEvent { Fixed = "1.0.0-alpha.10" });

        Assert.Equal(expected, AffectedVersionMatcher.Evaluate(Ecosystem.Npm, affected, version).IsAffected);
    }

    [Fact]
    public void Git_ranges_are_ignored()
    {
        var affected = Affected("GIT", new OsvEvent { Introduced = "0" });

        Assert.False(AffectedVersionMatcher.Evaluate(Ecosystem.Npm, affected, "1.0.0").IsAffected);
    }

    [Fact]
    public void Unparseable_installed_version_only_matches_explicit_list()
    {
        var affected = Affected("SEMVER", new OsvEvent { Introduced = "0" }) with { Versions = ["git+ssh://x"] };

        Assert.True(AffectedVersionMatcher.Evaluate(Ecosystem.Npm, affected, "git+ssh://x").IsAffected);
        Assert.False(AffectedVersionMatcher.Evaluate(Ecosystem.Npm, affected, "github:a/b").IsAffected);
    }

    private static OsvAffected Affected(string type, params OsvEvent[] events) => new()
    {
        Package = new OsvPackage("npm", "pkg"),
        Ranges = [new OsvRange { Type = type, Events = events }],
    };

    [Fact]
    public void Orders_versions_by_ecosystem_rules_with_unparseable_last()
    {
        var ordered = AffectedVersionMatcher.OrderVersions(Ecosystem.Npm, ["1.10.0", "weird", "1.2.0", "1.2.0", "1.2.0-rc.1", "also-weird"]);

        Assert.Equal(["1.2.0-rc.1", "1.2.0", "1.10.0", "also-weird", "weird"], ordered);
    }

    [Fact]
    public void Compact_storage_serialization_preserves_version_matching_without_package_or_git_ranges()
    {
        var original = new OsvAffected
        {
            Package = new OsvPackage("npm", "lodash", "pkg:npm/lodash"),
            Ranges =
            [
                new OsvRange { Type = "GIT", Events = [new OsvEvent { Introduced = "0" }] },
                new OsvRange { Type = "SEMVER", Events = [new OsvEvent { Introduced = "0" }, new OsvEvent { Fixed = "4.17.21" }] },
            ],
            Versions = [],
        };

        var json = OsvJson.SerializeAffectedForStorage(original);
        var restored = System.Text.Json.JsonSerializer.Deserialize<OsvAffected>(json, OsvJson.Options)!;

        Assert.DoesNotContain("\"package\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"GIT\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"versions\"", json, StringComparison.Ordinal);
        Assert.True(AffectedVersionMatcher.Evaluate(Ecosystem.Npm, restored, "4.17.20").IsAffected);
        Assert.False(AffectedVersionMatcher.Evaluate(Ecosystem.Npm, restored, "4.17.21").IsAffected);
    }
}
