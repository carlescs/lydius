using Lydius.Analyzers.Sca.Lockfiles;
using Lydius.Core.Dependencies;
using Lydius.Testing;

namespace Lydius.Analyzers.Sca.Tests;

public sealed class LockfileParserTests
{
    [Fact]
    public void NuGet_merges_targets_skips_projects_and_keeps_direct_flag()
    {
        var deps = NuGetLockfileParser.Parse(Read("nuget-app", "packages.lock.json"), "nuget-app/packages.lock.json");

        Assert.Equal(
            [
                new Dependency(Ecosystem.NuGet, "Microsoft.Extensions.Logging", "8.0.0", true, "nuget-app/packages.lock.json"),
                new Dependency(Ecosystem.NuGet, "Newtonsoft.Json", "12.0.3", true, "nuget-app/packages.lock.json"),
                new Dependency(Ecosystem.NuGet, "runtime.native.System", "4.3.0", false, "nuget-app/packages.lock.json"),
                new Dependency(Ecosystem.NuGet, "System.Text.Encodings.Web", "4.5.0", false, "nuget-app/packages.lock.json"),
            ],
            deps);
    }

    [Fact]
    public void Npm_v3_reads_direct_transitive_nested_scoped_and_aliased_packages()
    {
        var deps = NpmLockfileParser.Parse(Read("npm-app", "package-lock.json"), "package-lock.json");

        Assert.Equal(
            [
                new Dependency(Ecosystem.Npm, "@acme/widgets", "2.1.0", true, "package-lock.json"),
                new Dependency(Ecosystem.Npm, "lodash", "4.17.20", true, "package-lock.json"),
                new Dependency(Ecosystem.Npm, "minimist", "0.0.8", false, "package-lock.json"),
                new Dependency(Ecosystem.Npm, "minimist", "1.2.5", true, "package-lock.json"),
                new Dependency(Ecosystem.Npm, "mkdirp", "0.5.1", true, "package-lock.json"),
            ],
            deps);
    }

    [Fact]
    public void Npm_v1_reads_nested_tree_and_takes_direct_names_from_package_json()
    {
        var deps = NpmLockfileParser.Parse(
            Read("npm-legacy", "package-lock.json"), "package-lock.json", Read("npm-legacy", "package.json"));

        Assert.Equal(
            [
                new Dependency(Ecosystem.Npm, "minimist", "0.0.8", false, "package-lock.json"),
                new Dependency(Ecosystem.Npm, "minimist", "1.2.5", false, "package-lock.json"),
                new Dependency(Ecosystem.Npm, "mkdirp", "0.5.1", true, "package-lock.json"),
            ],
            deps);
    }

    [Fact]
    public void Npm_v1_resolves_aliases()
    {
        const string lockfile = """{ "lockfileVersion": 1, "dependencies": { "old": { "version": "npm:mkdirp@0.5.1" } } }""";

        var dep = Assert.Single(NpmLockfileParser.Parse(lockfile, "package-lock.json"));

        Assert.Equal(("mkdirp", "0.5.1"), (dep.Name, dep.Version));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{ "lockfileVersion": 3 }""")]
    public void Npm_invalid_lockfiles_throw_format_exception(string content) =>
        Assert.Throws<LockfileFormatException>(() => NpmLockfileParser.Parse(content, "package-lock.json"));

    [Theory]
    [InlineData("{")]
    [InlineData("""{ "version": 2 }""")]
    public void NuGet_invalid_lockfiles_throw_format_exception(string content) =>
        Assert.Throws<LockfileFormatException>(() => NuGetLockfileParser.Parse(content, "packages.lock.json"));

    private static string Read(params string[] path) => File.ReadAllText(TestPaths.Fixture(["sca", .. path]));
}
