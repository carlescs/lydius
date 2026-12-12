using Lydius.Core.Analysis;

namespace Lydius.Core.Tests.Analysis;

public sealed class PathExclusionsTests
{
    [Theory]
    [InlineData("samples/**", "samples/Demo/Program.cs", true)]
    [InlineData("samples/**", "src/samples/Program.cs", false)]
    [InlineData("samples/", "samples/Demo/Program.cs", true)]
    [InlineData("samples/", "samplesX/Program.cs", false)]
    [InlineData("*.Designer.cs", "src/Forms/Main.Designer.cs", true)]
    [InlineData("*.Designer.cs", "Main.Designer.cs", true)]
    [InlineData("*.Designer.cs", "src/Forms/Main.cs", false)]
    [InlineData("**/Migrations/**", "src/Data/Migrations/0001_Initial.cs", true)]
    [InlineData("**/Migrations/**", "Migrations/0001_Initial.cs", true)]
    [InlineData("src/*.cs", "src/a.cs", true)]
    [InlineData("src/*.cs", "src/deep/a.cs", false)]
    [InlineData("/web/dist/**", "web/dist/main.js", true)]
    [InlineData("./web\\dist/**", "web/dist/main.js", true)]
    [InlineData("SAMPLES/**", "samples/a.cs", true)]
    [InlineData("samples/**", "samples\\a.cs", true)]
    public void Matches_paths_relative_to_the_root(string pattern, string path, bool excluded)
    {
        Assert.Equal(excluded, new PathExclusions([pattern]).IsExcluded(path));
    }

    [Fact]
    public void Nothing_is_excluded_without_patterns()
    {
        Assert.False(PathExclusions.None.IsExcluded("src/a.cs"));
        Assert.True(new PathExclusions([" ", "# only a comment"]).IsEmpty);
    }

    [Fact]
    public void Normalizes_patterns()
    {
        Assert.Equal(
            ["samples/**", "docs/**", "*.min.js"],
            PathExclusions.Normalize([" samples/** ", "", "./docs\\**", "# comment", "/samples/**", "*.min.js"]));
    }

    [Fact]
    public void Validates_patterns()
    {
        Assert.Null(PathExclusions.Validate(["samples/**", "*.Designer.cs", ""]));
        Assert.Contains("outside the repository", PathExclusions.Validate(["../x/**"]), StringComparison.Ordinal);
        Assert.Contains("At most", PathExclusions.Validate([.. Enumerable.Range(0, PathExclusions.MaxPatterns + 1).Select(i => $"d{i}/**")]), StringComparison.Ordinal);
        Assert.Contains("longer than", PathExclusions.Validate([new string('a', PathExclusions.MaxPatternLength + 1)]), StringComparison.Ordinal);
        Assert.NotNull(PathExclusions.Validate(["a\u0001b"]));
        Assert.NotNull(PathExclusions.Validate([null]));
    }
}
