using Lydius.Core.Analysis;
using Lydius.Core.Contracts;
using Lydius.Core.Dependencies;
using Lydius.Core.Findings;
using Lydius.Testing;

namespace Lydius.Analyzers.Sca.Tests;

public sealed class ScaAnalyzerTests
{
    [Fact]
    public async Task Reports_vulnerable_packages_in_all_lockfiles()
    {
        var analyzer = new ScaAnalyzer(InMemoryAdvisorySource.FromFixtures());

        var result = await analyzer.ScanAsync(new Workspace(TestPaths.Fixture("sca")), AnalyzerOptions.Default, TestContext.Current.CancellationToken);

        Assert.Empty(result.Problems);
        Assert.Equal(
            [
                ("GHSA-jfh8-c2jp-5v3q", "gradle-app/gradle.lockfile", Severity.Critical),
                ("GHSA-36p3-wjmg-h94x", "maven-app/pom.xml", Severity.Critical), // spring-beans
                ("GHSA-36p3-wjmg-h94x", "maven-app/pom.xml", Severity.Critical), // spring-webmvc
                ("GHSA-jfh8-c2jp-5v3q", "maven-app/pom.xml", Severity.Critical),
                ("GHSA-36p3-wjmg-h94x", "maven-modules/api/pom.xml", Severity.Critical),
                ("GHSA-jfh8-c2jp-5v3q", "maven-modules/api/pom.xml", Severity.Critical),
                ("GHSA-xvch-5gv4-984h", "npm-app/package-lock.json", Severity.Critical),
                ("GHSA-xvch-5gv4-984h", "npm-legacy/package-lock.json", Severity.Critical),
                ("GHSA-ghhp-997w-qr28", "nuget-app/packages.lock.json", Severity.Critical),
                ("GHSA-35jh-r3h4-6jhm", "npm-app/package-lock.json", Severity.High),
                ("GHSA-5crp-9r3c-p9vr", "nuget-app/packages.lock.json", Severity.High),
            ],
            result.Findings.Select(f => (f.RuleId, f.Location.FilePath, f.Severity)));
    }

    [Fact]
    public async Task Several_installs_of_a_package_in_one_lockfile_give_one_finding()
    {
        var analyzer = new ScaAnalyzer(InMemoryAdvisorySource.FromFixtures());

        var result = await analyzer.ScanAsync(new Workspace(TestPaths.Fixture("sca", "npm-app")), AnalyzerOptions.Default, TestContext.Current.CancellationToken);

        var minimist = Assert.Single(result.Findings, f => f.RuleId == "GHSA-xvch-5gv4-984h");
        Assert.StartsWith("minimist 0.0.8, 1.2.5 is affected by GHSA-xvch-5gv4-984h (CVE-2021-44906)", minimist.Message, StringComparison.Ordinal);
        Assert.EndsWith("Fixed in 0.2.4, 1.2.6.", minimist.Message, StringComparison.Ordinal);
        Assert.Equal(new Uri("https://osv.dev/vulnerability/GHSA-xvch-5gv4-984h"), minimist.HelpUri);
        Assert.Equal(
            [[new PackageRef("minimist", "1.2.5")], [new PackageRef("mkdirp", "0.5.1"), new PackageRef("minimist", "0.0.8")]],
            minimist.DependencyPaths);
    }

    [Fact]
    public async Task Findings_show_how_a_transitive_dependency_gets_in()
    {
        var analyzer = new ScaAnalyzer(InMemoryAdvisorySource.FromFixtures());

        var result = await analyzer.ScanAsync(new Workspace(TestPaths.Fixture("sca", "nuget-app")), AnalyzerOptions.Default, TestContext.Current.CancellationToken);

        var encodings = Assert.Single(result.Findings, f => f.RuleId == "GHSA-ghhp-997w-qr28");
        Assert.Equal(
            [[new PackageRef("Microsoft.Extensions.Logging", "8.0.0"), new PackageRef("System.Text.Encodings.Web", "4.5.0")]],
            encodings.DependencyPaths);
        var newtonsoft = Assert.Single(result.Findings, f => f.RuleId == "GHSA-5crp-9r3c-p9vr");
        Assert.Equal(
            [[new PackageRef("Newtonsoft.Json", "12.0.3")], [new PackageRef("Fixture.Shared", null), new PackageRef("Newtonsoft.Json", "12.0.3")]],
            newtonsoft.DependencyPaths);
    }

    [Fact]
    public async Task Maven_findings_read_the_dependency_tree_and_show_how_a_transitive_dependency_gets_in()
    {
        var analyzer = new ScaAnalyzer(InMemoryAdvisorySource.FromFixtures());

        var result = await analyzer.ScanAsync(new Workspace(TestPaths.Fixture("sca", "maven-app")), AnalyzerOptions.Default, TestContext.Current.CancellationToken);

        Assert.Equal(8, result.Dependencies.Count); // from dependency-tree.txt, not only the POM's three
        var beans = Assert.Single(result.Findings, f => f.Message.StartsWith("org.springframework:spring-beans", StringComparison.Ordinal));
        Assert.Equal("GHSA-36p3-wjmg-h94x", beans.RuleId);
        Assert.EndsWith("Fixed in 5.3.18.", beans.Message, StringComparison.Ordinal);
        Assert.Equal(
            [[new PackageRef("org.springframework:spring-webmvc", "5.3.17"), new PackageRef("org.springframework:spring-beans", "5.3.17")]],
            beans.DependencyPaths);
        var log4j = Assert.Single(result.Findings, f => f.RuleId == "GHSA-jfh8-c2jp-5v3q");
        Assert.StartsWith("org.apache.logging.log4j:log4j-core 2.14.1 is affected by GHSA-jfh8-c2jp-5v3q (CVE-2021-44228)", log4j.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Queries_each_package_version_once_with_normalized_names()
    {
        var source = InMemoryAdvisorySource.FromFixtures();

        await new ScaAnalyzer(source).ScanAsync(new Workspace(TestPaths.Fixture("sca", "nuget-app")), AnalyzerOptions.Default, TestContext.Current.CancellationToken);

        var query = Assert.Single(source.Queries);
        Assert.Single(query, p => p == new PackageVersion(Ecosystem.NuGet, "newtonsoft.json", "12.0.3"));
        Assert.Equal(query.Count, query.Distinct().Count());
    }

    [Fact]
    public void Fingerprint_ignores_version_but_not_lockfile()
    {
        var match = new AdvisoryMatch(new PackageVersion(Ecosystem.Npm, "lodash", "4.17.20"), "GHSA-1", null, Severity.High, [], []);

        var before = ScaAnalyzer.CreateFinding([new Dependency(Ecosystem.Npm, "lodash", "4.17.19", true, "a/package-lock.json")], match);
        var after = ScaAnalyzer.CreateFinding([new Dependency(Ecosystem.Npm, "lodash", "4.17.20", true, "a/package-lock.json")], match);
        var elsewhere = ScaAnalyzer.CreateFinding([new Dependency(Ecosystem.Npm, "lodash", "4.17.20", true, "b/package-lock.json")], match);

        Assert.Equal(before.Fingerprint, after.Fingerprint);
        Assert.NotEqual(after.Fingerprint, elsewhere.Fingerprint);
    }

    [Fact]
    public async Task Skips_ignored_directories_and_excluded_paths_and_reports_broken_lockfiles()
    {
        var root = Directory.CreateTempSubdirectory("lydius-sca-").FullName;
        try
        {
            var lockfile = await File.ReadAllTextAsync(TestPaths.Fixture("sca", "npm-app", "package-lock.json"), TestContext.Current.CancellationToken);
            Write(root, "node_modules/x/package-lock.json", lockfile);
            Write(root, "src/bin/Debug/package-lock.json", lockfile);
            Write(root, "vendor/package-lock.json", lockfile);
            Write(root, "app/package-lock.json", lockfile);
            Write(root, "broken/package-lock.json", "{ not json");

            var options = new AnalyzerOptions { Exclude = ["vendor/**"] };
            var result = await new ScaAnalyzer(InMemoryAdvisorySource.FromFixtures())
                .ScanAsync(new Workspace(root), options, TestContext.Current.CancellationToken);

            Assert.Equal(["app/package-lock.json"], result.Dependencies.Select(d => d.ManifestPath).Distinct());
            Assert.Contains(result.Problems, p => p.Contains("broken/package-lock.json", StringComparison.Ordinal));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task Reads_restored_projects_without_a_lockfile_from_their_assets_file()
    {
        var root = Directory.CreateTempSubdirectory("lydius-sca-").FullName;
        try
        {
            var assets = await File.ReadAllTextAsync(TestPaths.Fixture("nuget-assets", "project.assets.json"), TestContext.Current.CancellationToken);
            Write(root, ".gitignore", "obj/\n");
            Write(root, "src/App/App.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\" />");
            Write(root, "src/App/obj/project.assets.json", assets);
            Write(root, "src/Locked/Locked.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\" />");
            Write(root, "src/Locked/obj/project.assets.json", assets);
            Write(root, "src/Locked/packages.lock.json", await File.ReadAllTextAsync(TestPaths.Fixture("sca", "nuget-app", "packages.lock.json"), TestContext.Current.CancellationToken));
            Write(root, "src/NotRestored/NotRestored.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\" />");

            var result = await new ScaAnalyzer(InMemoryAdvisorySource.FromFixtures())
                .ScanAsync(new Workspace(root), AnalyzerOptions.Default, TestContext.Current.CancellationToken);

            Assert.Empty(result.Problems);
            Assert.Equal(
                ["src/App/App.csproj", "src/Locked/packages.lock.json"],
                result.Dependencies.Select(d => d.ManifestPath).Distinct().Order(StringComparer.Ordinal));
            Assert.Contains(result.Findings, f => f.RuleId == "GHSA-5crp-9r3c-p9vr" && f.Location.FilePath == "src/App/App.csproj");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static void Write(string root, string relativePath, string content)
    {
        var path = Path.Combine(root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }
}
