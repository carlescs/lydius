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
            deps.Select(d => d with { DependsOn = [] }));
        Assert.Equal(
            ["System.Text.Encodings.Web@4.5.0"],
            Children(deps, "Microsoft.Extensions.Logging"));
        Assert.Equal(["runtime.native.System@4.3.0"], Children(deps, "Newtonsoft.Json"));
        Assert.Empty(Children(deps, "System.Text.Encodings.Web"));
    }

    [Fact]
    public void NuGet_assets_file_merges_targets_skips_projects_and_takes_direct_packages_from_the_project()
    {
        var parsed = NuGetAssetsFileParser.Read(
            File.ReadAllText(TestPaths.Fixture("nuget-assets", "project.assets.json")), "src/App/App.csproj");
        var deps = parsed.Dependencies;

        Assert.Equal(
            [
                new Dependency(Ecosystem.NuGet, "Microsoft.Extensions.Logging", "8.0.0", true, "src/App/App.csproj"),
                new Dependency(Ecosystem.NuGet, "Newtonsoft.Json", "12.0.3", true, "src/App/App.csproj"),
                new Dependency(Ecosystem.NuGet, "runtime.native.System", "4.3.0", false, "src/App/App.csproj"),
                new Dependency(Ecosystem.NuGet, "System.Text.Encodings.Web", "4.5.0", false, "src/App/App.csproj"),
            ],
            deps.Select(d => d with { DependsOn = [] }));
        Assert.Equal(["System.Text.Encodings.Web@4.5.0"], Children(deps, "Microsoft.Extensions.Logging"));
        Assert.Equal(["runtime.native.System@4.3.0"], Children(deps, "Newtonsoft.Json"));
        Assert.Equal(
            [[new PackageRef("Newtonsoft.Json", "12.0.3")], [new PackageRef("Fixture.Shared", null), new PackageRef("Newtonsoft.Json", "12.0.3")]],
            parsed.Graph.FindPaths(Ecosystem.NuGet, "Newtonsoft.Json", ["12.0.3"]));
    }

    [Theory]
    [InlineData("{")]
    [InlineData("""{ "version": 3 }""")]
    public void NuGet_invalid_assets_files_throw_format_exception(string content) =>
        Assert.Throws<LockfileFormatException>(() => NuGetAssetsFileParser.Read(content, "App.csproj"));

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
            deps.Select(d => d with { DependsOn = [] }));

        // Resolved the way Node does: nested copies first, then the top level.
        Assert.Equal(["lodash@4.17.20"], Children(deps, "@acme/widgets"));
        Assert.Equal(["minimist@0.0.8"], Children(deps, "mkdirp"));
        Assert.Empty(Children(deps, "lodash"));
    }

    [Fact]
    public void Npm_v3_reports_a_package_installed_in_several_folders_once()
    {
        const string lockfile = """
            {
              "lockfileVersion": 3,
              "packages": {
                "": { "dependencies": { "a": "1", "b": "1", "c": "1" } },
                "node_modules/a": { "version": "1.0.0", "dependencies": { "c": "1" } },
                "node_modules/b": { "version": "1.0.0", "dependencies": { "c": "2", "a": "1" } },
                "node_modules/b/node_modules/c": { "version": "2.0.0", "dependencies": { "d": "1" } },
                "node_modules/c": { "version": "1.0.0", "optionalDependencies": { "fsevents": "2" } },
                "node_modules/d/node_modules/c": { "version": "1.0.0" },
                "node_modules/d": { "version": "1.0.0" }
              }
            }
            """;

        var deps = NpmLockfileParser.Parse(lockfile, "package-lock.json");

        Assert.Equal(["a@1.0.0", "b@1.0.0", "c@1.0.0", "c@2.0.0", "d@1.0.0"], deps.Select(d => $"{d.Name}@{d.Version}"));
        Assert.True(deps.Single(d => d is { Name: "c", Version: "1.0.0" }).IsDirect);
        Assert.Equal(["a@1.0.0", "c@2.0.0"], Children(deps, "b"));
        Assert.Equal(["c@1.0.0"], Children(deps, "a"));
        Assert.Equal(["d@1.0.0"], Children(deps, "c", "2.0.0"));
        Assert.Empty(Children(deps, "c", "1.0.0")); // the optional package is not installed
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
            deps.Select(d => d with { DependsOn = [] }));
        Assert.Equal(["minimist@0.0.8"], Children(deps, "mkdirp"));
    }

    [Fact]
    public void Npm_v1_resolves_requires_through_enclosing_levels()
    {
        const string lockfile = """
            {
              "lockfileVersion": 1,
              "dependencies": {
                "a": {
                  "version": "1.0.0",
                  "requires": { "b": "1", "c": "1" },
                  "dependencies": {
                    "b": { "version": "1.0.0", "requires": { "c": "1" } }
                  }
                },
                "c": { "version": "1.0.0" }
              }
            }
            """;

        var deps = NpmLockfileParser.Parse(lockfile, "package-lock.json");

        Assert.Equal(["b@1.0.0", "c@1.0.0"], Children(deps, "a"));
        Assert.Equal(["c@1.0.0"], Children(deps, "b"));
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

    private static IEnumerable<string> Children(IReadOnlyList<Dependency> deps, string name, string? version = null) =>
        deps.Single(d => d.Name == name && (version is null || d.Version == version)).DependsOn.Select(c => $"{c.Name}@{c.Version}");

    private static string Read(params string[] path) => File.ReadAllText(TestPaths.Fixture(["sca", .. path]));
}
