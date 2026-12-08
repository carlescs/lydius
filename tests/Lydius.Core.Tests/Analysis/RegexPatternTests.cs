using Lydius.Core.Analysis;

namespace Lydius.Core.Tests.Analysis;

/// <summary>Nested quantifiers (regex-dos rules).</summary>
public sealed class RegexPatternTests
{
    [Theory]
    [InlineData(@"(a+)+", "(a+)")]
    [InlineData(@"^(\w+\s?)*$", @"(\w+\s?)")]
    [InlineData(@"((ab)*c?)+", "((ab)*c?)")]
    [InlineData(@"(?:\d+|x)*y", @"(?:\d+|x)")]
    [InlineData(@"(.*){2,}", "(.*)")]
    [InlineData(@"([a-z]+\.)+com", null)]
    [InlineData(@"(\d+)?", null)]
    [InlineData(@"(?=a+)+", null)]
    [InlineData(@"[(a+)+]", null)]
    [InlineData(@"\(a+\)+", null)]
    [InlineData(@"(\p{L}+,)*", null)]
    [InlineData(@"(a+", null)]
    [InlineData(@"^0x(_+[0-9a-fA-F]+)*$", null)]
    [InlineData(@"(_+\d+)*", null)]
    [InlineData(@"^(?: *(?:\n|$))+", null)]
    [InlineData(@"(_+\w+)*", @"(_+\w+)")]
    [InlineData(@"(a+a+)+", "(a+a+)")]
    [InlineData(@"(-+[a-z-]+)*", "(-+[a-z-]+)")]
    [InlineData(@"([a-z0-9\-]+\.?)+$", @"([a-z0-9\-]+\.?)")]
    public void Nested_quantifiers_are_found(string pattern, string? expected) =>
        Assert.Equal(expected, RegexPattern.NestedQuantifier(pattern));
}
