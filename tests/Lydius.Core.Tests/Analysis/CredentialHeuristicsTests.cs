using Lydius.Core.Analysis;

namespace Lydius.Core.Tests.Analysis;

/// <summary>
/// The heuristics shared by the C# and TypeScript hard-coded credential rules; each rule's own tests cover them in
/// code. Credential-shaped values contain <c>@@</c>, removed before the check, so Lydius's own scan stays clean.
/// </summary>
public sealed class CredentialHeuristicsTests
{
    [Theory]
    [InlineData("dbPassword", "hunter2")]
    [InlineData("ADMIN_PWD", "admin")]
    [InlineData("apiKey", "k3y-0@@123456789")]
    [InlineData("client-secret", "s3cr3t-v@@alue-42")]
    public void Credentials_are_values_in_credential_names(string name, string value) =>
        Assert.True(CredentialHeuristics.IsCredential(name, value.Replace("@@", string.Empty, StringComparison.Ordinal)));

    [Theory]
    [InlineData("passwordLabel", "Password")] // not a credential name
    [InlineData("password", "changeme")] // placeholder
    [InlineData("password", "")] // empty
    [InlineData("password", "DB_PASSWORD")] // environment variable name
    [InlineData("token", "lyd_token")] // keys and tokens need a digit and 8+ characters
    [InlineData("apiKey", "k3y-1")]
    [InlineData("password", "https://example.test/reset")]
    public void Names_placeholders_and_short_tokens_are_not(string name, string value) =>
        Assert.False(CredentialHeuristics.IsCredential(name, value));

    [Theory]
    [InlineData("Server=db.prod;Database=x;Pass@@word=Winter2025;", false)]
    [InlineData("Host=localhost;Port=5432;P@@wd=Winter2025", true)]
    [InlineData("Server=(localdb)\\mssqllocaldb;Pass@@word=Winter2025", true)]
    public void Connection_strings_with_a_password_say_whether_the_server_is_local(string text, bool local) =>
        Assert.Equal(local, CredentialHeuristics.ConnectionStringPassword(text.Replace("@@", string.Empty, StringComparison.Ordinal)));

    [Theory]
    [InlineData("Server=db;Database=x;Trusted_Connection=True")]
    [InlineData("Server=db;Password=${DB_PASSWORD}")]
    public void Connection_strings_without_a_real_password_are_not(string text) =>
        Assert.Null(CredentialHeuristics.ConnectionStringPassword(text));
}
