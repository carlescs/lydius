using System.Text.Json;

namespace Lydius.Plugins.Tests;

public sealed class RuleParameterTests
{
    private static readonly RuleParameterDefinition Limit =
        new("limit", RuleParameterType.Integer, "Limit", "How many.", JsonSerializer.SerializeToElement(3), 1, 10);

    [Theory]
    [InlineData("5", null)]
    [InlineData("0", "Must be between 1 and 10.")]
    [InlineData("11", "Must be between 1 and 10.")]
    [InlineData("2.5", "Must be a whole number.")]
    [InlineData("\"5\"", "Must be a whole number.")]
    public void Integers_are_whole_and_in_range(string json, string? error) =>
        Assert.Equal(error, Limit.Validate(JsonElement.Parse(json)));

    [Theory]
    [InlineData(RuleParameterType.Number, "0.5", null)]
    [InlineData(RuleParameterType.Number, "true", "Must be a number.")]
    [InlineData(RuleParameterType.Boolean, "false", null)]
    [InlineData(RuleParameterType.Boolean, "1", "Must be true or false.")]
    [InlineData(RuleParameterType.String, "\"x\"", null)]
    [InlineData(RuleParameterType.String, "1", "Must be text.")]
    [InlineData(RuleParameterType.Choice, "\"low\"", null)]
    [InlineData(RuleParameterType.Choice, "\"other\"", "Must be one of: low, high.")]
    public void Values_match_their_type(RuleParameterType type, string json, string? error) =>
        Assert.Equal(error, new RuleParameterDefinition("p", type, "P", "P.", Options: ["low", "high"]).Validate(JsonElement.Parse(json)));

    [Fact]
    public void Missing_and_invalid_values_take_the_default()
    {
        var set = new RuleParameters([Limit], new Dictionary<string, JsonElement> { ["limit"] = JsonSerializer.SerializeToElement(8) });
        var invalid = new RuleParameters([Limit], new Dictionary<string, JsonElement> { ["limit"] = JsonSerializer.SerializeToElement(99) });

        Assert.Equal(8, set.GetInt32("limit", -1));
        Assert.Equal(3, invalid.GetInt32("limit", -1));
        Assert.Equal(3, new RuleParameters([Limit]).GetInt32("limit", -1));
        Assert.Equal(-1, RuleParameters.Empty.GetInt32("limit", -1));
    }
}
