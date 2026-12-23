using Lydius.Core.Text;

namespace Lydius.Core.Tests.Text;

public sealed class MarkdownTests
{
    [Theory]
    [InlineData("ping @octocat", "ping @\u200boctocat")]
    [InlineData("<img src=x onerror=alert(1)>", "&lt;img src=x onerror=alert(1)&gt;")]
    [InlineData("see [here](https://evil.example)", "see \\[here\\](https://evil.example)")]
    [InlineData("a | b\nc", "a \\| b c")]
    [InlineData("**bold** `code` _it_", "\\*\\*bold\\*\\* \\`code\\` \\_it\\_")]
    public void Finding_text_cannot_format_link_mention_or_break_the_table(string text, string expected) =>
        Assert.Equal(expected, Markdown.Escape(text));

    [Fact]
    public void Paths_stay_in_one_code_span() =>
        Assert.Equal("`a'b\\|c d`", Markdown.Code("a`b|c\nd"));
}
