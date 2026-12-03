using Lydius.Analyzers.Sca.Lockfiles;
using Lydius.Core.Dependencies;
using Lydius.Testing;

namespace Lydius.Analyzers.Sca.Tests;

public sealed class DependencyGraphTests
{
    [Fact]
    public void Npm_v3_paths_start_at_direct_dependencies_and_follow_aliases()
    {
        var graph = NpmLockfileParser.Read(Read("npm-app", "package-lock.json"), "package-lock.json").Graph;

        Assert.Equal(
            ["minimist@1.2.5", "mkdirp@0.5.1 > minimist@0.0.8"],
            Format(graph.FindPaths(Ecosystem.Npm, "minimist", ["0.0.8", "1.2.5"])));
        Assert.Equal(
            ["lodash@4.17.20", "@acme/widgets@2.1.0 > lodash@4.17.20"],
            Format(graph.FindPaths(Ecosystem.Npm, "LoDash", ["4.17.20"])));
        Assert.Empty(graph.FindPaths(Ecosystem.Npm, "lodash", ["4.17.21"]));
    }

    [Fact]
    public void Npm_v3_resolves_the_nearest_install_and_workspace_members()
    {
        const string lockfile = """
            {
              "lockfileVersion": 3,
              "packages": {
                "": { "workspaces": ["packages/*"], "dependencies": { "a": "^1.0.0", "@x/app": "*" } },
                "node_modules/a": { "version": "1.0.0", "dependencies": { "b": "^2.0.0" } },
                "node_modules/a/node_modules/b": { "version": "2.0.0", "dependencies": { "c": "*", "missing": "*" } },
                "node_modules/b": { "version": "1.0.0" },
                "node_modules/c": { "version": "3.0.0" },
                "node_modules/@x/app": { "resolved": "packages/app", "link": true },
                "packages/app": { "name": "@x/app", "version": "0.1.0", "devDependencies": { "b": "^1.0.0" } }
              }
            }
            """;

        var graph = NpmLockfileParser.Read(lockfile, "package-lock.json").Graph;

        Assert.Equal(["a@1.0.0 > b@2.0.0"], Format(graph.FindPaths(Ecosystem.Npm, "b", ["2.0.0"])));
        Assert.Equal(["@x/app@0.1.0 > b@1.0.0"], Format(graph.FindPaths(Ecosystem.Npm, "b", ["1.0.0"])));
        Assert.Equal(["a@1.0.0 > b@2.0.0 > c@3.0.0"], Format(graph.FindPaths(Ecosystem.Npm, "c", ["3.0.0"])));
    }

    [Fact]
    public void Npm_v1_resolves_requires_in_own_then_enclosing_levels()
    {
        const string lockfile = """
            {
              "lockfileVersion": 1,
              "dependencies": {
                "a": {
                  "version": "1.0.0",
                  "requires": { "b": "*" },
                  "dependencies": {
                    "b": { "version": "2.0.0", "requires": { "c": "*" } }
                  }
                },
                "b": { "version": "1.0.0" },
                "c": { "version": "3.0.0" }
              }
            }
            """;

        var graph = NpmLockfileParser.Read(lockfile, "package-lock.json", """{ "dependencies": { "a": "1.0.0" } }""").Graph;

        Assert.Equal(["a@1.0.0 > b@2.0.0 > c@3.0.0"], Format(graph.FindPaths(Ecosystem.Npm, "c", ["3.0.0"])));

        // b@1.0.0 is installed, but nothing the project uses needs it.
        Assert.Empty(graph.FindPaths(Ecosystem.Npm, "b", ["1.0.0"]));
    }

    [Fact]
    public void Npm_v1_fixture_paths_and_a_lockfile_without_package_json_starts_at_unrequired_packages()
    {
        var lockfile = Read("npm-legacy", "package-lock.json");

        var withPackageJson = NpmLockfileParser.Read(lockfile, "package-lock.json", Read("npm-legacy", "package.json")).Graph;
        Assert.Equal(["mkdirp@0.5.1 > minimist@0.0.8"], Format(withPackageJson.FindPaths(Ecosystem.Npm, "minimist", ["0.0.8", "1.2.5"])));

        var withoutPackageJson = NpmLockfileParser.Read(lockfile, "package-lock.json").Graph;
        Assert.Equal(
            ["minimist@1.2.5", "mkdirp@0.5.1 > minimist@0.0.8"],
            Format(withoutPackageJson.FindPaths(Ecosystem.Npm, "minimist", ["0.0.8", "1.2.5"])));
    }

    [Fact]
    public void NuGet_paths_go_through_packages_and_project_references_per_framework()
    {
        const string lockfile = """
            {
              "version": 2,
              "dependencies": {
                "net8.0": {
                  "A": { "type": "Direct", "requested": "[1.0.0, )", "resolved": "1.0.0", "dependencies": { "B": "1.0.0" } },
                  "B": { "type": "Transitive", "resolved": "1.0.0", "dependencies": { "c": "2.0.0" } },
                  "C": { "type": "Transitive", "resolved": "2.0.0" },
                  "My.Library": { "type": "Project", "dependencies": { "C": "[2.0.0, )" } }
                },
                "net8.0/linux-x64": {
                  "B": { "type": "Transitive", "resolved": "1.0.0", "dependencies": { "runtime.native.B": "1.0.0" } },
                  "runtime.native.B": { "type": "Transitive", "resolved": "1.0.0" }
                },
                "net6.0": {
                  "D": { "type": "Direct", "requested": "[1.0.0, )", "resolved": "1.0.0", "dependencies": { "C": "1.5.0" } },
                  "C": { "type": "Transitive", "resolved": "1.5.0" }
                }
              }
            }
            """;

        var graph = NuGetLockfileParser.Read(lockfile, "packages.lock.json").Graph;

        Assert.Equal(["My.Library > C@2.0.0", "A@1.0.0 > B@1.0.0 > C@2.0.0"], Format(graph.FindPaths(Ecosystem.NuGet, "c", ["2.0.0"])));
        Assert.Equal(["D@1.0.0 > C@1.5.0"], Format(graph.FindPaths(Ecosystem.NuGet, "C", ["1.5.0"])));
        Assert.Equal(["A@1.0.0 > B@1.0.0 > runtime.native.B@1.0.0"], Format(graph.FindPaths(Ecosystem.NuGet, "runtime.native.b", ["1.0.0"])));
    }

    [Fact]
    public void Paths_are_unique_and_limited()
    {
        var graph = new DependencyGraph();
        var vulnerable = graph.AddNode(Ecosystem.Npm, "v", "1.0.0", isRoot: false);
        for (var i = 0; i < 20; i++)
        {
            graph.AddEdge(graph.AddNode(Ecosystem.Npm, $"root{i:D2}", "1.0.0", isRoot: true), vulnerable);
        }

        // Two installs of the same root give the same path once.
        graph.AddEdge(graph.AddNode(Ecosystem.Npm, "root00", "1.0.0", isRoot: true), vulnerable);

        var paths = graph.FindPaths(Ecosystem.Npm, "v", ["1.0.0"]);

        Assert.Equal(PackageRef.MaxPathsPerFinding, paths.Count);
        Assert.Equal(paths.Count, Format(paths).Distinct().Count());
        Assert.Equal("root00@1.0.0 > v@1.0.0", Format(paths)[0]);
        Assert.Empty(graph.FindPaths(Ecosystem.Npm, "v", ["1.0.0"], max: 0));
    }

    [Fact]
    public void Cycles_do_not_loop()
    {
        var graph = new DependencyGraph();
        var a = graph.AddNode(Ecosystem.Npm, "a", "1.0.0", isRoot: true);
        var b = graph.AddNode(Ecosystem.Npm, "b", "1.0.0", isRoot: false);
        var c = graph.AddNode(Ecosystem.Npm, "c", "1.0.0", isRoot: false);
        graph.AddEdge(a, b);
        graph.AddEdge(b, a);
        graph.AddEdge(b, c);
        graph.AddEdge(c, b);

        Assert.Equal(["a@1.0.0 > b@1.0.0 > c@1.0.0"], Format(graph.FindPaths(Ecosystem.Npm, "c", ["1.0.0"])));
    }

    private static List<string> Format(IReadOnlyList<IReadOnlyList<PackageRef>> paths) =>
        [.. paths.Select(p => string.Join(" > ", p))];

    private static string Read(params string[] path) => File.ReadAllText(TestPaths.Fixture(["sca", .. path]));
}
