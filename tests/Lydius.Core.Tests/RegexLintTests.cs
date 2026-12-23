using Lydius.Core.Analysis;

namespace Lydius.Core.Tests;

public sealed class RegexLintTests
{
    [Theory]
    [InlineData("a)", RegexIssue.Invalid)]
    [InlineData("(a", RegexIssue.Invalid)]
    [InlineData("[a", RegexIssue.Invalid)]
    [InlineData("*a", RegexIssue.Invalid)]
    [InlineData("[z-a]", RegexIssue.Invalid)]
    [InlineData("a{3,1}", RegexIssue.Invalid)]
    [InlineData("a[]b", RegexIssue.EmptyClass)]
    [InlineData("(a||b)", RegexIssue.EmptyAlternative)]
    [InlineData("ab|cd|", RegexIssue.EmptyAlternative)]
    [InlineData("a()b", RegexIssue.EmptyGroup)]
    [InlineData(@"a\x01", RegexIssue.ControlCharacter)]
    [InlineData("[aba]", RegexIssue.DuplicateInClass)]
    [InlineData("[a-zc]", RegexIssue.DuplicateInClass)]
    [InlineData(@"[\wa-z]", RegexIssue.DuplicateInClass)]
    [InlineData("[a]b", RegexIssue.SingleCharacterClass)]
    [InlineData("(a|b|c)", RegexIssue.SingleCharacterAlternatives)]
    [InlineData("a  b", RegexIssue.RepeatedSpaces)]
    [InlineData("^ab|cd|ef$", RegexIssue.MixedAnchors)]
    [InlineData("(a*)+", RegexIssue.RepeatsNothing)]
    [InlineData("(a|b?)*", RegexIssue.RepeatsNothing)]
    [InlineData("ab+?", RegexIssue.UselessLazyQuantifier)]
    [InlineData("a[0-9]", RegexIssue.VerboseSyntax)]
    [InlineData("a{0,1}", RegexIssue.VerboseSyntax)]
    [InlineData("[c\u0327d\u0327]", RegexIssue.CombinedCharacterInClass)]
    public void Finds(string pattern, RegexIssue issue) => Assert.Contains(issue, RegexLint.Check(pattern, emptyClasses: true).Select(p => p.Issue));

    [Theory]
    [InlineData(@"^[a-z\d]+(?:-[a-z\d]+)*$")]
    [InlineData("^(ab|cd)$")]
    [InlineData("^ab$|^cd$")]
    [InlineData(@"(?<year>\d{4})-(?<month>\d{2})\k<year>")]
    [InlineData(@"(?i)foo(?=bar)(?!baz)(?<=x)(?<!y)")]
    [InlineData(@"a.*?b\.[.]\p{L}+[^\s""']")]
    [InlineData("(ab|)c{2,3}{")]
    [InlineData(@"[\u4e00-\u9fa5\-_]")]
    [InlineData("[^]")]
    [InlineData("^")]
    [InlineData("")]
    public void Leaves_sound_patterns_alone(string pattern) => Assert.Empty(RegexLint.Check(pattern, emptyClasses: true));

    [Theory]
    [InlineData("[]a]")]
    [InlineData("[a-z&&[^b]]")]
    [InlineData(@"\Q(\E")]
    [InlineData("[a-z-[b]]")]
    [InlineData("(?(a)b|c)")]
    public void Leaves_syntax_of_one_dialect_alone(string pattern) => Assert.Empty(RegexLint.Check(pattern));

    [Fact]
    public void Counts_groups_and_their_names()
    {
        var groups = RegexLint.Groups(@"(a)(?:b)(?<name>c)(?=d)");

        Assert.Equal((2, "name"), (groups!.Value.Count, Assert.Single(groups.Value.Names)));
        Assert.Null(RegexLint.Groups("(a"));
    }

    [Fact]
    public void Nested_repetitions_and_alternatives_cost_more()
    {
        Assert.Equal(0, RegexLint.Complexity("abc"));
        Assert.Equal(1, RegexLint.Complexity("ab+"));
        Assert.True(RegexLint.Complexity("(a+|b*(c|d)?)*") > RegexLint.Complexity("a+b*c?d*"));
    }
}
