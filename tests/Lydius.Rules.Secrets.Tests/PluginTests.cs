using Lydius.Core.Findings;
using Lydius.Plugins;
using Lydius.Rules.Secrets;

namespace Lydius.Rules.Secrets.Tests;

/// <summary>The plugin describes itself: hosts list its rules from its attributes alone (ADR 0040).</summary>
public sealed class PluginTests
{
    /// <summary>Rule ids are part of every fingerprint: renaming or dropping one reopens every issue it found.</summary>
    private static readonly string[] KnownIds =
    [
        "secret/aws-access-key-id", "secret/aws-secret-access-key", "secret/azure-storage-key", "secret/generic",
        "secret/github-token", "secret/gitlab-token", "secret/google-api-key", "secret/jwt", "secret/npm-token",
        "secret/private-key", "secret/slack-token", "secret/slack-webhook", "secret/stripe-secret-key", "secret/url-credentials",
    ];

    [Fact]
    public void The_assembly_is_a_plugin() =>
        Assert.Equal("lydius.secrets", RuleMetadata.ReadPlugin(typeof(GitHubTokenRule).Assembly)?.Id);

    [Fact]
    public void Rule_ids_never_change() =>
        Assert.Equal(KnownIds, TestRules.All.Select(r => r.Id).Order(StringComparer.Ordinal));

    [Fact]
    public void Every_rule_is_described()
    {
        Assert.All(TestRules.All.Select(RuleMetadata.Of), rule =>
        {
            Assert.Equal(FindingKind.Secret, rule.Kind);
            Assert.False(string.IsNullOrWhiteSpace(rule.Name));
            Assert.False(string.IsNullOrWhiteSpace(rule.Description));
            Assert.NotNull(rule.Severity);
        });
    }

    [Fact]
    public void Generic_rules_run_last()
    {
        var order = new Analyzers.Secrets.SecretsAnalyzer(TestRules.All).Rules.Select(r => r.IsGeneric).ToList();

        Assert.Equal(order.Order(), order);
    }
}
