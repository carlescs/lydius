using Lydius.Core.Analysis;

namespace Lydius.Core.Tests.Analysis;

public class ReportPathResolverTests
{
    private static readonly string Root = OperatingSystem.IsWindows() ? @"C:\repo" : "/repo";

    private static readonly ReportPathResolver Resolver = new(Root,
    [
        "src/App/Services/Foo.cs",
        "src/Lib/Services/Foo.cs",
        "src/App/Program.cs",
        "web/src/app/app.ts",
        "web/src/main.ts",
        "tools/main.ts",
    ]);

    private static string Under(params string[] parts) => Path.Combine([Root, .. parts]);

    [Fact]
    public void Resolves_absolute_paths_inside_the_repository() =>
        Assert.Equal("src/App/Program.cs", Resolver.Resolve(Under("src", "App", "Program.cs"), Root, []));

    [Fact]
    public void Resolves_paths_relative_to_the_report_folder() =>
        Assert.Equal("web/src/app/app.ts", Resolver.Resolve("src/app/app.ts", Under("web"), []));

    [Fact]
    public void Resolves_paths_relative_to_the_root() =>
        Assert.Equal("src/App/Program.cs", Resolver.Resolve("src/App/Program.cs", Under("tests", "TestResults"), []));

    [Fact]
    public void Resolves_paths_relative_to_cobertura_sources() =>
        Assert.Equal("src/Lib/Services/Foo.cs", Resolver.Resolve("Services/Foo.cs", Under("out"), [Under("src", "Lib")]));

    [Theory]
    [InlineData("/home/runner/work/app/app/src/App/Program.cs", "src/App/Program.cs")]
    [InlineData(@"C:\agent\_work\1\s\web\src\main.ts", "web/src/main.ts")]
    [InlineData("file:///builds/g/app/src/Lib/Services/Foo.cs", "src/Lib/Services/Foo.cs")]
    [InlineData("/app/WEB/SRC/APP/APP.TS", "web/src/app/app.ts")]
    public void Resolves_paths_from_other_machines_by_their_trailing_segments(string reportPath, string expected) =>
        Assert.Equal(expected, Resolver.Resolve(reportPath, Under("out"), []));

    [Fact]
    public void Resolves_a_short_path_that_ends_one_repository_file() =>
        Assert.Equal("src/App/Program.cs", Resolver.Resolve("App/Program.cs", "/elsewhere", []));

    [Theory]
    [InlineData("Services/Foo.cs")] // ends two repository files
    [InlineData("/build/main.ts")] // ends with main.ts only, which two files have
    [InlineData("/build/src/Gone.cs")]
    [InlineData("")]
    public void Leaves_unknown_and_ambiguous_paths_unresolved(string reportPath) =>
        Assert.Null(Resolver.Resolve(reportPath, "/elsewhere", []));

    [Fact]
    public void Prefers_the_longest_matching_repository_path() =>
        Assert.Equal("web/src/main.ts", Resolver.Resolve("/ci/checkout/web/src/main.ts", "/elsewhere", []));
}
