using Lydius.Core.Analysis;

namespace Lydius.Core.Tests.Analysis;

public sealed class GitIgnoreTests
{
    [Theory]
    [InlineData("*.log", "app.log", true)]
    [InlineData("*.log", "logs/deep/app.log", true)]
    [InlineData("*.log", "app.log.txt", false)]
    [InlineData("secret.txt", "a/b/secret.txt", true)]
    [InlineData("/secret.txt", "a/secret.txt", false)]
    [InlineData("/secret.txt", "secret.txt", true)]
    [InlineData("config/local.json", "config/local.json", true)]
    [InlineData("config/local.json", "src/config/local.json", false)]
    [InlineData("**/local.json", "src/config/local.json", true)]
    [InlineData("**/local.json", "local.json", true)]
    [InlineData("a/**/b", "a/b", true)]
    [InlineData("a/**/b", "a/x/y/b", true)]
    [InlineData("dist/**", "dist/main.js", true)]
    [InlineData("file?.txt", "file1.txt", true)]
    [InlineData("file?.txt", "file10.txt", false)]
    [InlineData("file[0-9].txt", "file7.txt", true)]
    [InlineData("file[!0-9].txt", "file7.txt", false)]
    [InlineData("\\#hash", "#hash", true)]
    [InlineData("trailing   ", "trailing", true)]
    public void Matches_files_like_git(string pattern, string path, bool ignored)
    {
        var rules = GitIgnore.Parse(string.Empty, pattern);

        Assert.Equal(ignored, rules.Match(path, isDirectory: false) ?? false);
    }

    [Fact]
    public void Trailing_slash_matches_directories_only()
    {
        var rules = GitIgnore.Parse(string.Empty, "build/");

        Assert.True(rules.Match("src/build", isDirectory: true));
        Assert.Null(rules.Match("src/build", isDirectory: false));
    }

    [Fact]
    public void Later_negations_win_and_comments_are_skipped()
    {
        var rules = GitIgnore.Parse(string.Empty, "# comment\n\n*.env\n!example.env\r\n");

        Assert.True(rules.Match("prod.env", isDirectory: false));
        Assert.False(rules.Match("example.env", isDirectory: false));
        Assert.Null(rules.Match("comment", isDirectory: false));
    }

    [Fact]
    public void Patterns_are_relative_to_their_directory()
    {
        var rules = GitIgnore.Parse("web", "/dist\nlocal.json");

        Assert.True(rules.Match("web/dist", isDirectory: true));
        Assert.Null(rules.Match("dist", isDirectory: true));
        Assert.True(rules.Match("web/src/local.json", isDirectory: false));
        Assert.Null(rules.Match("local.json", isDirectory: false));
    }
}
