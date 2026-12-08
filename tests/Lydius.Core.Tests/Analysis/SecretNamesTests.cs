using Lydius.Core.Analysis;

namespace Lydius.Core.Tests.Analysis;

/// <summary>Secret names are matched word by word (insecure-random rules).</summary>
public sealed class SecretNamesTests
{
    [Theory]
    [InlineData("GenerateApiKey", true)]
    [InlineData("CSRFToken", true)]
    [InlineData("reset_code", true)]
    [InlineData("sessionId", true)]
    [InlineData("NewSalt", true)]
    [InlineData("cacheKey", false)]
    [InlineData("monkey", false)]
    [InlineData("tokenizer", false)]
    [InlineData("zipCode", false)]
    [InlineData("pivot", false)]
    public void Secret_names_are_matched_by_word(string name, bool expected) =>
        Assert.Equal(expected, SecretNames.IsSecretName(name));
}
