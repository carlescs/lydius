using Lydius.Analyzers.Secrets;
using Lydius.Testing;

namespace Lydius.Rules.Secrets.Tests;

/// <summary>Each rule fires on a realistic secret and stays quiet on a near miss.</summary>
public sealed class SecretRuleTests
{
    public static TheoryData<string, string> Positives => new()
    {
        { "secret/private-key", FakeSecrets.Get("private-key") },
        { "secret/aws-access-key-id", $"aws_access_key_id = {FakeSecrets.Get("aws-access-key-id")}" },
        { "secret/aws-secret-access-key", $"aws_secret_access_key = {FakeSecrets.Get("aws-secret-access-key")}" },
        { "secret/github-token", $"git clone https://{FakeSecrets.Get("github-token")}@github.com/acme/app" },
        { "secret/gitlab-token", $"GITLAB_TOKEN={FakeSecrets.Get("gitlab-token")}" },
        { "secret/stripe-secret-key", $"Stripe.ApiKey = {FakeSecrets.Get("stripe-secret-key")};" },
        { "secret/azure-storage-key", $"DefaultEndpointsProtocol=https;AccountName=acme;AccountKey={FakeSecrets.Get("azure-storage-key")};" },
        { "secret/slack-token", $"SLACK_BOT={FakeSecrets.Get("slack-token")}" },
        { "secret/slack-webhook", $"webhook: {FakeSecrets.Get("slack-webhook")}" },
        { "secret/google-api-key", $"maps.key={FakeSecrets.Get("google-api-key")}" },
        { "secret/npm-token", $"//registry.npmjs.org/:_authToken={FakeSecrets.Get("npm-token")}" },
        { "secret/jwt", $"Authorization: Bearer {FakeSecrets.Get("jwt")}" },
        { "secret/url-credentials", $"postgres://app:{FakeSecrets.Get("password")}@db.internal:5432/app" },
        { "secret/generic", $"private const string ClientSecret = \"{FakeSecrets.Get("password")}\";" },
        { "secret/generic", $"\"DbPassword\": \"{FakeSecrets.Get("password")}\"" },
    };

    public static TheoryData<string, string> NearMisses => new()
    {
        { "secret/private-key", "-----BEGIN " + "PRIVATE KEY-----\n...\n-----END " + "PRIVATE KEY-----" },
        { "secret/aws-access-key-id", "aws_access_key_id = AKIAIOSFODNN7EXAMPLE" },
        { "secret/aws-secret-access-key", "aws_secret_access_key = wJalrXUtnFEMI/K7MDENG/bPxRfiCYEXAMPLEKEY" },
        { "secret/github-token", "gh" + "p_shorttoken" },
        { "secret/gitlab-token", "glp" + "at-short" },
        { "secret/stripe-secret-key", "sk_" + "test_" + "4eC39HqLyjWDarjtT1zdp7dc" },
        {
            "secret/azure-storage-key",
            "UseDevelopmentStorage=true;AccountKey=Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==;"
        },
        { "secret/slack-token", "xo" + "xb-123" },
        { "secret/slack-webhook", "https://hooks.slack" + ".com/services/T000/B000/XXXX" },
        { "secret/google-api-key", "AI" + "zaShort" },
        { "secret/npm-token", "np" + "m_short" },
        { "secret/jwt", "ey" + "JhbGciOiJIUzI1NiJ9" },
        { "secret/url-credentials", "postgres://app:${DB_PASSWORD}@db.internal/app" },
        { "secret/url-credentials", "amqp://guest:guest@localhost:5672" },
        { "secret/generic", "password = \"changeme-changeme\"" },
        { "secret/generic", "\"tokenEndpoint\": \"https://login.acme.dev/oauth2/v2.0/token\"" },
        { "secret/generic", "AdminApiKey: \"dev-admin-key\"" },
        { "secret/generic", "var secret = \"aaaaaaaaaaaaaaaa\";" },
        { "secret/generic", "public const string TokenVariable = \"LYDIUS_TOKEN\";" },
        { "secret/generic", "const LATEST_BUILD_FILES_TOKEN = 'angularLatestBuildFiles';" },
        { "secret/generic", "nextLastSignificantToken = \"?NonExpressionParenKeyword\";" },
        { "secret/generic", "\"./lib/tokenize\": \"./lib/tokenize.js\"," },
        { "secret/generic", "password: \"[type=password]\"," },
        { "secret/generic", "nextLastSignificantToken = \"?InterpolationInJSX\";" },
        { "secret/generic", "\"Unexpected_token_1012\": \"予期しないトークンです。\"," },
    };

    [Theory]
    [MemberData(nameof(Positives))]
    public void Finds(string ruleId, string text) =>
        Assert.Contains(ruleId, Scan(text).Select(f => f.RuleId));

    [Theory]
    [MemberData(nameof(NearMisses))]
    public void Ignores(string ruleId, string text) =>
        Assert.DoesNotContain(ruleId, Scan(text).Select(f => f.RuleId));

    [Fact]
    public void Every_rule_has_a_positive_and_a_negative_case()
    {
        var rules = TestRules.All.Select(r => r.Id).ToHashSet();

        Assert.Equal(rules, Positives.Select(row => row.Data.Item1).ToHashSet());
        Assert.Equal(rules, NearMisses.Select(row => row.Data.Item1).ToHashSet());
    }

    [Fact]
    public void Generic_rules_do_not_repeat_specific_findings()
    {
        var findings = Scan($"github_token = \"{FakeSecrets.Get("github-token")}\"");

        Assert.Equal(["secret/github-token"], findings.Select(f => f.RuleId));
    }

    [Fact]
    public void Rule_ids_are_unique() =>
        Assert.Equal(TestRules.All.Count, TestRules.All.Select(r => r.Id).Distinct().Count());

    [Theory]
    [InlineData("", 0)]
    [InlineData("aaaa", 0)]
    [InlineData("abab", 1)]
    [InlineData("abcd", 2)]
    public void Entropy_is_bits_per_character(string value, double expected) =>
        Assert.Equal(expected, Entropy.Shannon(value), precision: 6);

    private static List<Core.Findings.Finding> Scan(string text) =>
        [.. new SecretsAnalyzer(TestRules.All).ScanText("file.txt", text, []).Select(r => r.Finding)];
}
