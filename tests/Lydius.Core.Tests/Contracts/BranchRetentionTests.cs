using Lydius.Core.Contracts;

namespace Lydius.Core.Tests.Contracts;

public sealed class BranchRetentionTests
{
    [Theory]
    [InlineData("claude/*", "claude/fix-login", true)]
    [InlineData("claude/*", "claude/a/b", true)]
    [InlineData("claude/*", "claude", false)]
    [InlineData("claude/*", "feature/claude/x", false)]
    [InlineData("feature/*", "feature/", true)]
    [InlineData("qa", "qa", true)]
    [InlineData("qa", "qa2", false)]
    [InlineData("qa", "QA", false)]
    [InlineData("*", "anything/at/all", true)]
    [InlineData("release-?", "release-1", true)]
    [InlineData("release-?", "release-10", false)]
    [InlineData("*-hotfix", "v1-hotfix", true)]
    [InlineData("*-hotfix", "v1-hotfix-2", false)]
    [InlineData("a*b*c", "axxbyyc", true)]
    [InlineData("a*b*c", "axxbyy", false)]
    public void Matches_globs(string pattern, string branch, bool expected) =>
        Assert.Equal(expected, BranchRetention.Matches(pattern, branch));

    [Fact]
    public void First_matching_rule_wins()
    {
        BranchRetentionRule[] rules =
        [
            new("release/*", 0),
            new("claude/*", 7),
            new("*", 30),
        ];

        Assert.Equal(0, BranchRetention.FirstMatch(rules, "release/1.0")!.Days);
        Assert.Equal(7, BranchRetention.FirstMatch(rules, "claude/x")!.Days);
        Assert.Equal(30, BranchRetention.FirstMatch(rules, "dev")!.Days);
        Assert.Null(BranchRetention.FirstMatch(rules[..2], "dev"));
    }

    [Fact]
    public void Validates_patterns_days_duplicates_and_count()
    {
        Assert.Null(BranchRetention.Validate([new("claude/*", 7), new("qa", 0)], "rules"));

        var errors = BranchRetention.Validate([new(" ", 7), new("a", -1), new("b", 3651), new("a ", 1)], "rules");
        Assert.NotNull(errors);
        var messages = errors["rules"];
        Assert.Contains(messages, m => m.StartsWith("Rule 1: a pattern", StringComparison.Ordinal));
        Assert.Contains(messages, m => m.StartsWith("Rule 2: days", StringComparison.Ordinal));
        Assert.Contains(messages, m => m.StartsWith("Rule 3: days", StringComparison.Ordinal));
        Assert.Contains(messages, m => m.Contains("already used", StringComparison.Ordinal));

        var tooMany = Enumerable.Range(0, BranchRetention.MaxRules + 1).Select(i => new BranchRetentionRule($"b{i}", 1)).ToList();
        Assert.NotNull(BranchRetention.Validate(tooMany, "rules"));
    }
}
