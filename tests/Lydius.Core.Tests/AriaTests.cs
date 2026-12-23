using Lydius.Core.Analysis;

namespace Lydius.Core.Tests;

public sealed class AriaTests
{
    [Theory]
    [InlineData("aria-hidden", "true", true)]
    [InlineData("aria-hidden", "yes", false)]
    [InlineData("aria-current", "page", true)]
    [InlineData("aria-level", "2", true)]
    [InlineData("aria-level", "two", false)]
    [InlineData("aria-busy", "1", false)]
    [InlineData("aria-label", "anything", true)]
    public void Knows_the_values_of_attributes(string attribute, string value, bool expected) => Assert.Equal(expected, Aria.IsValue(attribute, value));

    [Theory]
    [InlineData("email", true)]
    [InlineData("section-a shipping postal-code", true)]
    [InlineData("username webauthn", true)]
    [InlineData("mail", false)]
    [InlineData("email shipping", false)]
    public void Knows_autocomplete_values(string value, bool expected) => Assert.Equal(expected, Aria.IsAutocomplete(value));

    [Fact]
    public void Knows_what_roles_need_and_support()
    {
        Assert.True(Aria.IsRole("Button"));
        Assert.False(Aria.IsRole("widget"));
        Assert.Equal(["aria-checked"], Aria.RequiredAttributes("switch"));
        Assert.Empty(Aria.RequiredAttributes("button"));
        Assert.True(Aria.Supports("button", "aria-pressed"));
        Assert.False(Aria.Supports("link", "aria-pressed"));
        Assert.Equal("navigation", Aria.ImplicitRole("nav"));
        Assert.Equal("button", Aria.NativeElement("button"));
        Assert.Null(Aria.NativeElement("tree"));
    }
}
